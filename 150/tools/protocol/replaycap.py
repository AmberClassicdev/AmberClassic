#!/usr/bin/env python3
"""Turns a decoded LoLReplay export (<id>.paquets.jsonl.gz from lrf150.py, files 150/replays/ of the project) into a wirecheck.py
capture: one line per server packet (seconds, peer 0, channel, opcode, length, hex). Riot's batches (0xFF on channels 3 and 4) are
split into their packets first.

Batch layout (1.0.0.150, read from the replays: every batch of three games walks to its exact end): u8 0xFF, u8 packet count; the
first packet as u8 size then the whole packet; each next one a bitfield byte (bits 2-7 the size, 63 = a size byte follows; bit 0 set =
same opcode as the previous packet, else an opcode byte; bit 1 set = net id of the previous packet plus an i8, else a u32 net id),
then its bytes after the 5-byte header.

Usage: replaycap.py <export.jsonl.gz> <capture.txt>, then wirecheck.py <capture.txt>. Use only replays of the 1.0.0.150 exe
(header clientHash 36cc42353916738937185998666ca3ac); 1.0.0.1501 is another exe.
"""
import gzip
import json
import struct
import sys


def unbatch(b):
    count, at = b[1], 2
    size = b[at]
    at += 1
    first = b[at:at + size]
    at += size
    out = [first]
    opcode, net_id = first[0], struct.unpack_from('<I', first, 1)[0]
    for _ in range(count - 1):
        bits = b[at]
        at += 1
        if not bits & 1:
            opcode = b[at]
            at += 1
        if bits & 2:
            net_id = (net_id + struct.unpack_from('<b', b, at)[0]) & 0xFFFFFFFF
            at += 1
        else:
            net_id = struct.unpack_from('<I', b, at)[0]
            at += 4
        size = bits >> 2
        if size == 63:
            size = b[at]
            at += 1
        out.append(bytes([opcode]) + struct.pack('<I', net_id) + b[at:at + size])
        at += size
    if at != len(b):
        raise ValueError(f"batch walk ends at {at}, batch is {len(b)}")
    return out


def main(source, target):
    with gzip.open(source, 'rt') as lines, open(target, 'w') as out:
        header = json.loads(next(lines)).get('header', {})
        if header.get('clientHash') != '36cc42353916738937185998666ca3ac':
            print(f"warning: client {header.get('clientVersion')} is not the 1.0.0.150 exe", file=sys.stderr)
        for line in lines:
            entry = json.loads(line)
            if not entry.get('hex') or 'ch' not in entry:
                continue
            data = bytes.fromhex(entry['hex'])
            packets = unbatch(data) if data[0] == 0xFF and entry['ch'] in (3, 4) else [data]
            for packet in packets:
                out.write(f"{entry['t'] / 1000:.3f} 0 {entry['ch']} {packet[0]:02x} {len(packet)} {packet.hex()}\n")


if __name__ == '__main__':
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
