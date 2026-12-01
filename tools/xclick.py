#!/usr/bin/env python3
"""Click at display coordinates via XTest (for Xvfb GUI automation).
Usage: DISPLAY=:95 python3 tools/xclick.py <x> <y>
"""
import ctypes
import os
import sys
import time

DISPLAY = os.environ.get("DISPLAY", ":95")
X11 = ctypes.CDLL("libX11.so.6")
XTST = ctypes.CDLL("libXtst.so.6")
X11.XOpenDisplay.restype = ctypes.c_void_p
X11.XDefaultRootWindow.restype = ctypes.c_ulong

x, y = int(sys.argv[1]), int(sys.argv[2])
dpy = X11.XOpenDisplay(DISPLAY.encode())
assert dpy, f"cannot open {DISPLAY}"
root = X11.XDefaultRootWindow(dpy)
X11.XWarpPointer(dpy, 0, root, 0, 0, 0, 0, x, y)
X11.XFlush(dpy)
time.sleep(0.3)
XTST.XTestFakeButtonEvent(dpy, 1, 1, 0)
X11.XFlush(dpy)
time.sleep(0.15)
XTST.XTestFakeButtonEvent(dpy, 1, 0, 0)
X11.XFlush(dpy)
print(f"clicked ({x}, {y}) on {DISPLAY}")
