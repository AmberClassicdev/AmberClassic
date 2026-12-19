#!/usr/bin/env python3
"""Rewrites the champion list of the practice panel inside the built DoInitAction tag of Riot.Hud.Main (sprite 20505).

The tag in HudPracticePanel.cs was compiled by JPEXS and tried in the game. A JPEXS of another version compiles the whole class
differently (same source, other bytes), so the list is changed in the compiled tag itself instead: the names are added to the end
of the constant pool, the one push that builds `practiceChampions` is written again, and the class's enclosing ActionIf gets the
new length. Nothing else moves. Run with --check to prove the writer gives back the current tag for the current list.

usage: set_champions.py HudPracticePanel.cs PracticePanel.as [--check]
Reads the list from PracticePanel.as (static var practiceChampions) and prints the new base64 body of the tag, 200 characters a line.
"""
import base64
import re
import struct
import sys


def actions(code):
    at = 0
    while at < len(code):
        op = code[at]
        length = struct.unpack_from('<H', code, at + 1)[0] if op >= 0x80 else 0
        yield at, op, code[at + 3:at + 3 + length] if op >= 0x80 else b''
        at += 3 + length if op >= 0x80 else 1


def push_items(data):
    at, items = 0, []
    while at < len(data):
        kind = data[at]
        size = {1: 4, 2: 0, 3: 0, 4: 1, 5: 1, 6: 8, 7: 4, 8: 1, 9: 2}.get(kind)
        if kind == 0:
            size = data.index(b'\0', at + 1) - at
        if size is None:
            raise ValueError(f'push type {kind}')
        items.append(data[at:at + 1 + size])
        at += 1 + size
    return items


def constant(index):
    return bytes([8, index]) if index < 256 else b'\x09' + struct.pack('<H', index)


def index_of(item):
    return item[1] if item[0] == 8 else struct.unpack_from('<H', item, 1)[0] if item[0] == 9 else None


def rewrite(tag, names):
    sprite, code = tag[:2], tag[2:]
    acts = list(actions(code))
    assert acts[0][1] == 0x88, 'the tag starts with its constant pool'
    pool_data = acts[0][2]
    pool = pool_data[2:].split(b'\0')[:struct.unpack_from('<H', pool_data, 0)[0]]
    marker = pool.index(b'practiceChampions')
    target = [(at, data) for at, op, data in acts
              if op == 0x96 and len(push_items(data)) > 3 and index_of(push_items(data)[1]) == marker]
    assert len(target) == 1, 'one push builds practiceChampions'
    at, data = target[0]
    items = push_items(data)
    assert items[-1][0] == 7 and struct.unpack_from('<i', items[-1], 1)[0] == len(items) - 3, 'the push ends with the count'
    for name in names:
        if name.encode() not in pool:
            pool.append(name.encode())
    new_pool = struct.pack('<H', len(pool)) + b''.join(entry + b'\0' for entry in pool)
    new_push = b''.join(items[:2] + [constant(pool.index(name.encode())) for name in reversed(names)]) + b'\x07' + struct.pack('<i', len(names))
    grown = len(new_push) - len(data)
    out = bytearray(code)
    out[at + 3:at + 3 + len(data)] = new_push
    struct.pack_into('<H', out, at + 1, len(new_push))
    # Every branch that starts before the push and lands after it grows with it; none may land inside it.
    for jump_at, op, jump in acts:
        if op not in (0x99, 0x9D):
            continue
        offset = struct.unpack('<h', jump)[0]
        lands = jump_at + 5 + offset
        if jump_at < at < lands:
            struct.pack_into('<h', out, jump_at + 3, offset + grown)
        else:
            assert not (lands <= at < jump_at), 'a backward branch crosses the push'
    # A function body that holds the push would need its code size changed: there is none (the list is a static of the class).
    for function_at, op, header in acts:
        if op in (0x8E, 0x9B):
            size = struct.unpack_from('<H', header, len(header) - 2)[0]
            body = function_at + 3 + len(header)
            assert not (body <= at < body + size), 'the push is inside a function'
    first = acts[0]
    return sprite + b'\x88' + struct.pack('<H', len(new_pool)) + new_pool + bytes(out[first[0] + 3 + len(pool_data):])


def main():
    source = open(sys.argv[1]).read()
    block = source[source.index('(138, 20505,'):]
    block = block[:block.index('),\n') if '),\n' in block[:block.index('];')] else block.index('];')]
    tag = base64.b64decode(''.join(re.findall(r'"([A-Za-z0-9+/=]+)"', block)[1:]))
    names = re.findall(r'"([^"]+)"', re.search(r'practiceChampions = \[(.*?)\];', open(sys.argv[2]).read()).group(1))
    result = rewrite(tag, names)
    if '--check' in sys.argv:
        print('same' if result == tag else f'different: {len(tag)} -> {len(result)} bytes, {len(names)} names')
        return
    text = base64.b64encode(result).decode()
    for i in range(0, len(text), 200):
        print(text[i:i + 200])


if __name__ == '__main__':
    main()
