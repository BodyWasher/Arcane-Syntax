"""Compiles Assets/FX/Shaders/*.fx (fx_2_0) and wraps the bytecode in an .xnb that tModLoader loads as an Effect.

Usage: python tools/fx2xnb.py [Name ...]   (no names: every shader)

Windows: needs fxc.exe from the Windows SDK (the newest found under Windows Kits\\10\\bin).
Linux: Wine runs tools/d3dcompile.py with a Windows Python and Microsoft's d3dcompiler_47.dll (the same compiler fxc uses,
byte-identical output), all in FXC_HOME (default ~/.local/share/fxc): py/python.exe (embeddable Python), bin/d3dcompiler_47.dll,
prefix/ (the Wine prefix, made on first run). Shaders may #include files next to them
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


FXC_HOME = os.environ.get('FXC_HOME', os.path.expanduser('~/.local/share/fxc'))


def wine_compiler():
    """Linux: a function compiling (fx, out) through Wine, or None if the toolchain is missing."""
    py = os.path.join(FXC_HOME, 'py', 'python.exe')
    dll = os.path.join(FXC_HOME, 'bin', 'd3dcompiler_47.dll')
    if not (os.path.exists(py) and os.path.exists(dll)):
        return None
    script = os.path.join(FXC_HOME, 'bin', 'd3dcompile.py')
    with open(os.path.join(HERE, 'd3dcompile.py'), 'rb') as f, open(script, 'wb') as g:
        g.write(f.read())   # the dll is found next to the script
    env = dict(os.environ, WINEPREFIX=os.path.join(FXC_HOME, 'prefix'), WINEDEBUG='-all', WINEDLLOVERRIDES='d3dcompiler_47=n,b')

    def win(path):
        return 'Z:' + os.path.abspath(path).replace('/', '\\')

    def compile_fx(fx, out):
        return subprocess.run(['wine', py, win(script), win(fx), win(out)], capture_output=True, text=True, env=env)
    return compile_fx


def main():
    if os.name == 'nt':
        fxc = find_fxc()
        if not fxc:
            print('fxc.exe not found (install the Windows SDK)')
            sys.exit(1)

        def compile_fx(fx, out):
            return subprocess.run([fxc, '/nologo', '/T', 'fx_2_0', '/O3', '/Fo', out, fx], capture_output=True, text=True, cwd=SHADERS)
    else:
        compile_fx = wine_compiler()
        if not compile_fx:
            print('Wine toolchain not found in', FXC_HOME, '(see the docstring)')
            sys.exit(1)
    wanted = {n.lower() for n in sys.argv[1:]}
    ok = True
    for fx in sorted(glob.glob(os.path.join(SHADERS, '*.fx'))):
        name = os.path.basename(fx)[:-3]
        if wanted and name.lower() not in wanted:
            continue
        tmp = fx[:-3] + '.fxb'
        r = compile_fx(fx, tmp)
        if r.returncode != 0 or not os.path.exists(tmp):
            print('FAILED', name)
            print(r.stdout, '\n'.join(l for l in r.stderr.splitlines() if 'MESA' not in l and 'pci id' not in l))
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
