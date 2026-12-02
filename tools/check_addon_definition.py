"""
Checks a Cosmic Fauna addon mod's creature definitions before you load the game.

Usage:  python check_addon_definition.py <your addon mod folder>

It reads Data/CosmicFauna/index.txt, then every file listed there, and checks each one the way Cosmic Fauna will
(Addons/AddonDefinitions.cs, AddonLoader.Check): known field names, numbers that are numbers, the rules on values,
and that every model it names is really in the mod. The field list comes from the C# itself, so this can't fall
behind it. Exit code 0 when everything is fine.
"""
import os
import re
import sys
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, '..', 'Mod', 'Data', 'Scripts', 'CosmicFauna', 'Addons', 'AddonDefinitions.cs')
if not os.path.isfile(SOURCE):
    SOURCE = os.path.join(HERE, 'AddonDefinitions.cs')      # the addon kit carries a copy beside this script


def definition_fields():
    """The public fields of AddonCreatureDefinition: name -> C# type."""
    text = open(SOURCE, encoding='utf-8').read()
    start = text.index('public class AddonCreatureDefinition')
    end = text.index('public sealed class AddonSpecies')
    fields = {}
    for m in re.finditer(r'public\s+([\w<>]+)\s+(\w+)\s*(?:=|;)', text[start:end]):
        fields[m.group(2)] = m.group(1)
    return fields


def check_file(path, mod, fields, problems):
    name = os.path.relpath(path, mod)
    try:
        root = ET.parse(path).getroot()
    except ET.ParseError as e:
        problems.append('%s: not valid XML (%s)' % (name, e))
        return
    if root.tag != 'AddonCreatureDefinition':
        problems.append('%s: the outer element must be <AddonCreatureDefinition>, not <%s>' % (name, root.tag))
        return
    values = {}
    for child in root:
        if child.tag not in fields:
            near = [f for f in fields if f.lower() == child.tag.lower()]
            hint = ' (did you mean %s? names are case-sensitive)' % near[0] if near else ''
            problems.append('%s: unknown field <%s>%s' % (name, child.tag, hint))
            continue
        kind = fields[child.tag]
        if kind == 'List<string>':
            values[child.tag] = [s.text or '' for s in child if s.tag == 'string']
            if any(s.tag != 'string' for s in child):
                problems.append('%s: <%s> holds <string> items only' % (name, child.tag))
            continue
        text = (child.text or '').strip()
        if kind in ('int',):
            if not re.fullmatch(r'-?\d+', text):
                problems.append('%s: <%s> must be a whole number, not "%s"' % (name, child.tag, text))
                continue
            values[child.tag] = int(text)
        elif kind in ('float', 'double'):
            try:
                values[child.tag] = float(text)
            except ValueError:
                problems.append('%s: <%s> must be a number (with a dot, not a comma), not "%s"' % (name, child.tag, text))
        elif kind == 'bool':
            if text not in ('true', 'false'):
                problems.append('%s: <%s> must be true or false' % (name, child.tag))
            values[child.tag] = text == 'true'
        else:
            values[child.tag] = text

    def get(field, default):
        return values.get(field, default)

    key = get('Key', '')
    if not key:
        problems.append('%s: it needs a <Key>' % name)
    elif not re.fullmatch(r'[A-Za-z0-9_-]+', key):
        problems.append('%s: Key "%s" may only use letters, digits, _ and -' % (name, key))
    elif '_' not in key:
        print('note  %s: Key "%s" has no prefix. Start it with your mod name (e.g. MyMod_%s) so it cannot clash.' % (name, key, key))
    if not get('Name', ''):
        problems.append('%s: it needs a <Name>' % name)
    if not get('HeadModel', ''):
        problems.append('%s: it needs a <HeadModel>' % name)
    segments = get('Segments', 0)
    if not 0 <= segments <= 32:
        problems.append('%s: Segments must be 0 to 32' % name)
    seg_models = get('SegmentModels', [])
    if segments > 0 and not get('SegmentModel', '') and len(seg_models) < segments:
        problems.append('%s: it has %d Segments but no SegmentModel, and only %d SegmentModels' % (name, segments, len(seg_models)))
    for f in ('SegmentLength', 'HeadRadius', 'TailRadius', 'Health', 'TurnRate'):
        if f in values and values[f] <= 0:
            problems.append('%s: %s must be above 0' % (name, f))
    if get('MaxScale', 1.1) < get('MinScale', 0.9) or get('MinScale', 0.9) <= 0:
        problems.append('%s: MinScale must be above 0 and MaxScale at least MinScale' % name)
    if get('GroupMax', 1) < get('GroupMin', 1) or get('GroupMin', 1) < 1:
        problems.append('%s: GroupMin must be at least 1 and GroupMax at least GroupMin' % name)
    if get('MaxDistance', 2500) < get('MinDistance', 800):
        problems.append('%s: MaxDistance must be at least MinDistance' % name)
    if get('Behaviour', 'Drifter').lower() not in ('drifter', 'wanderer', 'skittish', 'predator'):
        problems.append('%s: Behaviour must be Drifter, Wanderer, Skittish or Predator' % name)
    if get('SpawnIn', 'DeepSpace').lower() not in ('deepspace', 'nearasteroids', 'bioclouds', 'anywhere'):
        problems.append('%s: SpawnIn must be DeepSpace, NearAsteroids, BioClouds or Anywhere' % name)
    if get('Prey', 'Ships').lower() not in ('ships', 'astronauts', 'both'):
        problems.append('%s: Prey must be Ships, Astronauts or Both' % name)
    for f in ('GlowCalm', 'GlowCurious', 'GlowAngry', 'GlowAfraid', 'CloudColour'):
        if f in values and not re.fullmatch(r'\s*[\d.]+\s*,\s*[\d.]+\s*,\s*[\d.]+\s*', values[f]):
            problems.append('%s: %s must be three numbers like "0.3, 0.8, 1.0"' % (name, f))

    models = [get('HeadModel', '')] + ([get('SegmentModel', '')] if get('SegmentModel', '') else []) + [m for m in seg_models if m]
    for model in models:
        if model and not os.path.isfile(os.path.join(mod, model.replace('\\', os.sep).replace('/', os.sep))):
            problems.append('%s: model "%s" is not in the mod folder' % (name, model))
    return key


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    mod = sys.argv[1]
    fields = definition_fields()
    index = os.path.join(mod, 'Data', 'CosmicFauna', 'index.txt')
    if not os.path.isfile(index):
        print('FAIL  no Data/CosmicFauna/index.txt in %s. Cosmic Fauna only reads the files listed there.' % mod)
        return 1
    problems, keys = [], []
    files = [l.strip() for l in open(index, encoding='utf-8') if l.strip() and not l.strip().startswith('#')]
    if not files:
        problems.append('index.txt lists no files')
    for f in files:
        path = os.path.join(mod, 'Data', 'CosmicFauna', f)
        if not os.path.isfile(path):
            problems.append('index.txt lists %s, but it is not there' % f)
            continue
        key = check_file(path, mod, fields, problems)
        if key:
            if key in keys:
                problems.append('Key "%s" is used twice' % key)
            keys.append(key)
    for p in problems:
        print('FAIL  ' + p)
    if not problems:
        print('PASS  %d creature(s): %s' % (len(keys), ', '.join(keys)))
    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main())
