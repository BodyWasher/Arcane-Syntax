"""Compiles Assets/FX/Shaders/*.fx (fx_2_0) and wraps the bytecode in an .xnb that tModLoader loads as an Effect.

Usage: python tools/fx2xnb.py [Name ...]   (no names: every shader)

Needs fxc.exe from the Windows SDK (the newest found under Windows Kits\\10\\bin). Shaders may #include files next to them
(Trail.fxh). Commit both the .fx and the .xnb: the game reads only the .xnb, the .fx is not packed into the mod.
"""
import glob
import os
import struct
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.normpath(os.path.join(HERE, '..', 'Assets', 'FX', 'Shaders'))


def find_fxc():
    found = sorted(glob.glob(r'C:\Program Files (x86)\Windows Kits\10\bin\10.*\x64\fxc.exe'))
    return found[-1] if found else None


def b7(n):
    """7-bit encoded int, as .NET BinaryWriter writes it."""
    out = bytearray()
    while True:
        b = n & 0x7F
        n >>= 7
        out.append(b | (0x80 if n else 0))
        if not n:
            return bytes(out)


def xnb(bytecode):
    """XNB container (Windows, version 5, uncompressed) with one Effect: reader list, then the raw effect bytecode."""
    reader = b'Microsoft.Xna.Framework.Content.EffectReader'
    body = b7(1) + b7(len(reader)) + reader + struct.pack('<i', 0) + b7(0) + b7(1) + struct.pack('<I', len(bytecode)) + bytecode
    head = b'XNBw' + bytes([5, 0])
    return head + struct.pack('<I', len(head) + 4 + len(body)) + body


def main():
    fxc = find_fxc()
    if not fxc:
        print('fxc.exe not found (install the Windows SDK)')
        sys.exit(1)
    wanted = {n.lower() for n in sys.argv[1:]}
    ok = True
    for fx in sorted(glob.glob(os.path.join(SHADERS, '*.fx'))):
        name = os.path.basename(fx)[:-3]
        if wanted and name.lower() not in wanted:
            continue
        tmp = fx[:-3] + '.fxb'
        r = subprocess.run([fxc, '/nologo', '/T', 'fx_2_0', '/O3', '/Fo', tmp, fx], capture_output=True, text=True, cwd=SHADERS)
        if r.returncode != 0:
            print('FAILED', name)
            print(r.stdout, r.stderr)
            ok = False
            continue
        with open(tmp, 'rb') as f:
            code = f.read()
        os.remove(tmp)
        with open(fx[:-3] + '.xnb', 'wb') as f:
            f.write(xnb(code))
        print('ok', name, len(code), 'bytes')
    sys.exit(0 if ok else 1)


if __name__ == '__main__':
    main()
