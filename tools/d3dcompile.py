"""Compiles one .fx to fx_2_0 bytecode with d3dcompiler_47.dll: the same call fxc.exe makes. Run with a Windows Python
(on Linux: under Wine, see fx2xnb.py). Usage: python d3dcompile.py <in.fx> <out.bin>"""
import ctypes
import os
import sys
from ctypes import c_char_p, c_size_t, c_uint, c_void_p, POINTER, byref

D3D_COMPILE_STANDARD_FILE_INCLUDE = 1
OPTIMIZATION_LEVEL3 = 1 << 15


class Blob:
    """ID3DBlob: vtable slots 3 = GetBufferPointer, 4 = GetBufferSize."""

    def __init__(self, ptr):
        self.ptr = ptr

    def _fn(self, slot, restype):
        vtbl = ctypes.cast(self.ptr, POINTER(POINTER(c_void_p))).contents
        return ctypes.WINFUNCTYPE(restype, c_void_p)(vtbl[slot])

    def bytes(self):
        if not self.ptr:
            return b""
        p = self._fn(3, c_void_p)(self.ptr)
        n = self._fn(4, c_size_t)(self.ptr)
        return ctypes.string_at(p, n)


def main():
    src_path, out_path = sys.argv[1], sys.argv[2]
    src = open(src_path, "rb").read()
    here = os.path.dirname(os.path.abspath(__file__))
    local = os.path.join(here, "d3dcompiler_47.dll")   # Microsoft's dll next to this script beats Wine's built-in one
    os.chdir(os.path.dirname(os.path.abspath(src_path)))   # #include files sit next to the shader
    d3d = ctypes.WinDLL(local if os.path.exists(local) else "d3dcompiler_47")
    code, errors = c_void_p(), c_void_p()
    hr = d3d.D3DCompile(src, c_size_t(len(src)), c_char_p(os.path.basename(src_path).encode()), None,
                        c_void_p(D3D_COMPILE_STANDARD_FILE_INCLUDE), None, b"fx_2_0", c_uint(OPTIMIZATION_LEVEL3), c_uint(0),
                        byref(code), byref(errors))
    msg = Blob(errors.value).bytes().decode(errors="replace")
    if msg:
        sys.stderr.write(msg)
    if hr < 0 or not code.value:
        sys.exit(1)
    open(out_path, "wb").write(Blob(code.value).bytes())


main()
