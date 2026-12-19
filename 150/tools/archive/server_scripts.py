"""Builds the server scripts of an Amberline 150 installation from a 1.0.0.132 game release.

The 1.0.0.150 client (game release 0.0.0.133) ships its spell, item, talent and character scripts without code; they were the
server's part. The newest release with that code is the game project's release 0.0.0.68 (1.0.0.132). The server reads it beside the
1.0.0.150 game, at projects/lol_game_client/releases/0.0.0.68 (GameDataPaths.FindServerScripts). This tool copies from a 0.0.0.68
release folder (its DATA and LEVELS, as rads.py extracts them from the archive's RADS bundle, or as a 1.0.0.132 install has them)
exactly the files the server reads there, and writes a manifest of them. Nothing is committed to the repository: the output goes into
the client bundle the installer lays out.

    python3 -I server_scripts.py <0.0.0.68 release folder> <output folder> [--zip <file.zip>]

The output folder gets projects/lol_game_client/releases/0.0.0.68/{DATA,LEVELS} and server-scripts.json; --zip writes the same tree
into a zip, to unpack in the game folder.
"""
import argparse
import hashlib
import json
import os
import shutil
import sys
import zipfile

RELEASE = '0.0.0.68'
PREFIX = ('projects', 'lol_game_client', 'releases', RELEASE)


def wanted(parts):
    """Whether a release-relative path (split, original case) is a file the server reads from the scripts release."""
    lower = [p.lower() for p in parts]
    name = lower[-1]
    if lower[0] == 'data' and len(lower) == 3:
        if lower[1] in ('spells', 'items', 'talents', 'scripts') and name.endswith('.luaobj'):
            return True
        # GameDataPaths.KeepCastTypeOfTheScript compares a scripted spell's 132 record with the 150 one.
        if lower[1] == 'spells' and name.endswith('.inibin'):
            return True
    if lower[0] == 'data' and len(lower) == 5 and lower[1] == 'characters' and lower[3] == 'scripts' and name.endswith('.luaobj'):
        return True
    # GameDataPaths.Under: a level script the 1.0.0.150 release lacks (the Crystal Scar's behaviour trees and the rest).
    if lower[0] == 'levels' and len(lower) == 4 and lower[2] == 'scripts':
        return True
    return False


def collect(release):
    files = []
    for top in os.listdir(release):
        if top.lower() not in ('data', 'levels'):
            continue
        for directory, _, names in os.walk(os.path.join(release, top)):
            for name in names:
                full = os.path.join(directory, name)
                parts = os.path.relpath(full, release).split(os.sep)
                if wanted(parts):
                    files.append(('/'.join(parts), full))
    files.sort()
    return files


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('release', help='the 1.0.0.132 game release folder (holds DATA and LEVELS)')
    parser.add_argument('output', help='the folder to write projects/lol_game_client/releases/0.0.0.68 into')
    parser.add_argument('--zip', help='also write the tree into this zip')
    args = parser.parse_args()
    spells = os.path.join(args.release, 'DATA', 'Spells')
    if not os.path.isdir(spells):
        sys.exit(f'{args.release} has no DATA/Spells: not a game release folder')
    files = collect(args.release)
    if not any(path.lower().endswith('.luaobj') for path, _ in files):
        sys.exit('no .luaobj found')
    target = os.path.join(args.output, *PREFIX)
    manifest = []
    for path, full in files:
        into = os.path.join(target, *path.split('/'))
        os.makedirs(os.path.dirname(into), exist_ok=True)
        shutil.copyfile(full, into)
        with open(full, 'rb') as stream:
            data = stream.read()
        manifest.append({'path': path, 'size': len(data), 'sha256': hashlib.sha256(data).hexdigest()})
    record = {'project': 'lol_game_client', 'release': RELEASE, 'files': manifest}
    with open(os.path.join(target, 'server-scripts.json'), 'w', encoding='utf-8') as stream:
        json.dump(record, stream, indent=1)
    if args.zip:
        with zipfile.ZipFile(args.zip, 'w', zipfile.ZIP_DEFLATED) as archive:
            for path, _ in files:
                archive.write(os.path.join(target, *path.split('/')), '/'.join(PREFIX + (path,)))
            archive.write(os.path.join(target, 'server-scripts.json'), '/'.join(PREFIX + ('server-scripts.json',)))
    print(f'{len(files)} files, {sum(m["size"] for m in manifest)} bytes -> {target}')


if __name__ == '__main__':
    main()
