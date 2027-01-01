#!/usr/bin/env python3
"""Builds the part that gives the old Twisted Treeline (LEVELS/Map4) its own music back (see README.md).

usage: build.py <1.0.0.150 game folder> <1.0.0.132 GameMusicEvents_bank00.fsb> <output zip> [folder for the built files, for a test]
"""
import hashlib, os, re, struct, sys, zipfile

CUE, THEME, FIRST_SEGMENT, FIRST_LINK = 45, 0x32, 149, 0xBF          # free numbers in 1.0.0.150's music
OLD_THEME, OLD_SEGMENTS, OLD_LINKS = 0x17, range(0x1D, 0x24), range(0x20, 0x27)   # the same theme in LoL_Audio_Main_V29M.fev
TRACKS = ["LoL_MUSIC_TreelineINTRO_142", "LoL_MUSIC_TreelineLANING_142", "LoL_MUSIC_TreelinePUSHING_180"]
BANK = b"GameMusicEvents_bank00\0"
STOCK = {
    "bank": "F624B91D26336E8596EF54F73DA74CFD48DEDFAB1C2EAC4D1F110F0BC5EA4F72",
    "fev": "47E6969D896B58D83D0FD16F2334FED1D0DEBF013B7D275A685F12FDF6DE43A2",
    "constants": "36F22BECCCCD1C4FC962693AD96F7250259C2674E2F52D7AF86BE86DED10B597",
    "old fev": "54D0B83D0CA875D29F85DE9C56F21B1E5221C922ED3D68AF886E82712166D23B",
    "old bank": "316859D76565507229EB0391107B0C372593A2B25F7AA22D254586955D776CF4",
}

u32 = lambda value: struct.pack("<I", value)
u16 = lambda value: struct.pack("<H", value)
get32 = lambda data, at=0: struct.unpack_from("<I", data, at)[0]
get16 = lambda data, at=0: struct.unpack_from("<H", data, at)[0]
pad = lambda size: -size % 32
sha = lambda data: hashlib.sha256(data).hexdigest().upper()


def read(name, *path):
    data = open(os.path.join(*path), "rb").read()
    if sha(data) != STOCK[name]: sys.exit(f"{name}: not the expected stock file ({sha(data)})")
    return data


def samples(bank):
    """(header, data) of each sample of an FSB4 bank, and what follows the last header."""
    count, headers, size = struct.unpack_from("<3I", bank, 4)
    at, data, found = 48, 48 + headers, []
    for _ in range(count):
        length = get16(bank, at)
        header, packed = bank[at:at + length], get32(bank, at + 36)
        found.append((header, bank[data:data + packed]))
        at, data = at + length, data + packed + pad(packed)
    assert data == len(bank) == 48 + headers + size
    return found, bank[at:48 + headers]


def chunks(body):
    at, found = 0, []
    while at < len(body):
        size = get32(body, at)
        found.append((body[at + 4:at + 8], body[at + 8:at + size]))
        at += size
    assert at == len(body)
    return found


chunk = lambda tag, body: u32(len(body) + 8) + tag + body
join = lambda found: b"".join(chunk(*each) for each in found)


def music(project):
    """Where the music ("comp", the last chunk) starts, and its parts."""
    at = project.rindex(b"comp") - 4
    assert at + get32(project, at) == len(project)
    return at, chunks(project[at + 8:])


def build_bank(stock, old):
    found, rest = samples(stock)
    tracks = {header[2:32].rstrip(b"\0").decode(): (header, data) for header, data in samples(old)[0]}
    headers = b"".join(header for header, _ in found) + b"".join(tracks[name][0] for name in TRACKS) + rest
    headers += bytes(pad(48 + len(headers)))
    tail = b"".join(tracks[name][1] + bytes(pad(len(tracks[name][1]))) for name in TRACKS)
    body = stock[48 + get32(stock, 8):]
    head = stock[:4] + struct.pack("<3I", len(found) + len(TRACKS), len(headers), len(body) + len(tail)) + stock[16:48] + headers
    return head, body, tail, len(found)


def build_project(stock, old, first_sample):
    at, parts = music(stock)
    source = dict(music(old)[1])
    segment = {number: FIRST_SEGMENT + index for index, number in enumerate(OLD_SEGMENTS)}
    link = {number: FIRST_LINK + index for index, number in enumerate(OLD_LINKS)}
    old_segments, old_themes, old_links = (chunks(source[tag]) for tag in (b"sgms", b"thms", b"lnks"))
    first_old_sample, built = 0x1D, []
    for tag, body in parts:
        inner = chunks(body) if tag in (b"cues", b"lnks", b"sgms", b"thms", b"scns") else []
        if tag == b"cues":
            (_, entries), = inner
            count, length = struct.unpack_from("<HH", entries)
            numbers, names, name = entries[4:4 + 4 * count], entries[4 + 4 * count:], b"Map_Treeline\0"
            assert len(names) == length and u32(CUE) not in [numbers[i:i + 4] for i in range(0, len(numbers), 4)]
            body = chunk(b"entl", u16(count + 1) + u16(length + len(name)) + numbers + u32(CUE) + names + name)
        elif tag == b"lnks":
            new = []
            for kind, data in inner:
                if kind == b"lnkh": data = u16(get16(data) + len(link))
                if kind == b"lfsh":
                    for old_kind, old_data in old_links:
                        if old_kind != b"lnk ": continue
                        (first, fields), *others = chunks(old_data)
                        number, target, flags = struct.unpack("<3I", fields)
                        if number in link: new.append((b"lnk ", join([(first, struct.pack("<3I", link[number], segment[target], flags)), *others])))
                    data = u16(get16(data) + len(segment))
                new.append((kind, data))
            for kind, data in old_links:
                if kind == b"lfsd" and get32(data) in segment:
                    count = get16(data, 4)
                    new.append((kind, u32(segment[get32(data)]) + u16(count) + b"".join(u32(link[n]) for n in struct.unpack_from(f"<{count}I", data, 6))))
            body = join(new)
        elif tag == b"sgms":
            added = []
            for kind, data in old_segments:
                if kind == b"sgmd" and get32(data) in segment:
                    assert get32(data, 4) == OLD_THEME and data.endswith(BANK + data[-4:])
                    added.append((segment[get32(data)], first_sample + get32(data, len(data) - 4) - first_old_sample, data[8:-4]))
            new = []
            for kind, data in inner:
                if kind == b"sgmh": data = u16(get16(data) + len(added))
                if kind == b"smpf":
                    new += [(b"sgmd", u32(number) + u32(THEME) + middle + u32(sample)) for number, sample, middle in added]
                    (_, strings), (_, uses) = chunks(data)
                    count = get32(strings)
                    offsets, text = list(struct.unpack_from(f"<{count}I", strings, 4)), strings[4 + 4 * count:]
                    assert count == first_sample
                    for name in TRACKS:
                        offsets.append(len(text))
                        text += b"music/treelinemapmusic/" + name.encode() + b".aif\0"
                    data = join([(b"str ", u32(len(offsets)) + b"".join(map(u32, offsets)) + text),
                        (b"smpm", u32(get32(uses) + len(added)) + uses[4:] + b"".join(u32(number) + u32(0) + u32(sample) for number, sample, _ in added))])
                new.append((kind, data))
            body = join(new)
        elif tag == b"thms":
            (theme,) = [data for kind, data in old_themes if kind == b"thm " and get32(data, 8) == OLD_THEME]
            (kind, fields), *others = chunks(theme)
            assert fields[-4:] == u32(OLD_SEGMENTS[0])
            fields = u32(THEME) + fields[4:-4] + u32(segment[OLD_SEGMENTS[0]])
            inner[0] = (inner[0][0], u16(get16(inner[0][1]) + 1))
            body = join(inner + [(b"thm ", join([(kind, fields), *others]))])
        elif tag == b"scns":
            (head, scene) = inner
            body = join([head, (scene[0], scene[1][:4] + u16(get16(scene[1], 4) + 1) + scene[1][6:] + u32(CUE) + u32(THEME))])
        built.append((tag, body))
    return stock[:at] + chunk(b"comp", join(built))


def main():
    game, old_bank, output = sys.argv[1:4]
    sounds = os.path.join(game, "DATA", "Sounds", "FMOD")
    stock_bank = read("bank", sounds, "GameMusicEvents_bank00.fsb")
    head, body, tail, count = build_bank(stock_bank, read("old bank", old_bank))
    project = build_project(read("fev", sounds, "LoL_Audio.fev"), read("old fev", sounds, "LoL_Audio_Main_V29M.fev"), count)
    constants = re.sub(rb"(aud_FMODMusicCueID +=\s+)12\b", rb"\g<1>%d" % CUE, read("constants", game, "LEVELS", "Map4", "Constants.var"))
    assert sha(constants) != STOCK["constants"]
    with zipfile.ZipFile(output, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as part:
        for name, data in (("bank-head.bin", head), ("bank-tail.bin", tail), ("LoL_Audio.fev", project)):
            part.writestr(zipfile.ZipInfo(name, (2027, 1, 1, 0, 0, 0)), data, zipfile.ZIP_DEFLATED)
    for name, data in (("bank", head + body + tail), ("bank head", head), ("fev", project), ("constants", constants), ("part", open(output, "rb").read())):
        print(f"{name}: {len(data)} {sha(data)}")
    if len(sys.argv) > 4:
        os.makedirs(sys.argv[4], exist_ok=True)
        for name, data in (("GameMusicEvents_bank00.fsb", head + body + tail), ("LoL_Audio.fev", project), ("Constants.var", constants)):
            open(os.path.join(sys.argv[4], name), "wb").write(data)


main()
