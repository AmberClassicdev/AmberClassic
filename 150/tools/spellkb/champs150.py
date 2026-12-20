"""Lists, for the 1.0.0.150 champions that have a written spell script (150/scripts/Spells), their four spells and ExtraSpell1-8 from the
character inibins, in champspells8.txt's form: python3 champs150.py <game>/DATA <150/scripts/Spells> > champspells150.txt"""
import os, sys, inibin

data, written = sys.argv[1], {n[:-4].lower() for n in os.listdir(sys.argv[2]) if n.lower().endswith('.lua')}
chars = os.path.join(data, 'Characters')
for champ in sorted(os.listdir(chars), key=str.lower):
    path = os.path.join(chars, champ, champ + '.inibin')
    if not os.path.isfile(path): continue
    c = inibin.load(path)
    def name(key):
        v = c.get(inibin.h('Data*' + key))
        return v if isinstance(v, str) and v and v.lower() not in ('none', 'basespell') else ''
    slots = [name('Spell%d' % i) for i in range(1, 5)]
    if not all(slots) or not any(s.lower() in written for s in slots): continue
    # Not a hero (Zyra's plants, Vilemaw): its four slots are attacks.
    if any('attack' in x.lower() or 'missile' in x.lower() for x in slots): continue
    print(champ, ' '.join(slots), '|', ' '.join(name('ExtraSpell%d' % i) for i in range(1, 9)))
