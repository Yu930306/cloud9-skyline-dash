#!/usr/bin/env python3
"""Keyboard-input test for SKYLINE DASH: sends real X11 key events to the
game window under Xvfb and screenshots each stage.

Usage: DISPLAY=:96 python3 tools/keytest.py
Expects the game already running (no --demo) on the same display.
Writes /tmp/keytest_*.png and prints PASS/FAIL per stage.
"""
import ctypes
import os
import subprocess
import sys
import time

DISPLAY = os.environ.get("DISPLAY", ":96")
X11 = ctypes.CDLL("libX11.so.6")
XTST = ctypes.CDLL("libXtst.so.6")

X11.XOpenDisplay.restype = ctypes.c_void_p
X11.XOpenDisplay.argtypes = [ctypes.c_char_p]
X11.XDefaultRootWindow.restype = ctypes.c_ulong
X11.XKeysymToKeycode.restype = ctypes.c_ubyte
X11.XFetchName.restype = ctypes.c_int
XTST.XTestFakeKeyEvent.argtypes = [ctypes.c_void_p, ctypes.c_uint, ctypes.c_int, ctypes.c_ulong]
XTST.XTestFakeKeyEvent.restype = ctypes.c_int

KEYSYMS = {
    "Return": 0xFF0D, "space": 0x20, "Escape": 0xFF1B,
    "Up": 0xFF52, "Down": 0xFF54, "Left": 0xFF51, "Right": 0xFF53,
    "w": 0x77, "a": 0x61, "s": 0x73, "d": 0x64, "r": 0x72, "p": 0x70,
}

dpy = X11.XOpenDisplay(DISPLAY.encode())
assert dpy, f"cannot open display {DISPLAY}"
root = X11.XDefaultRootWindow(dpy)


def find_game_window():
    # XQueryTree on root, pick the child whose name contains SKYLINE.
    n = ctypes.c_uint(0)
    children = ctypes.POINTER(ctypes.c_ulong)()
    X11.XQueryTree(dpy, root, ctypes.byref(ctypes.c_ulong()),
                   ctypes.byref(ctypes.c_ulong()), ctypes.byref(children),
                   ctypes.byref(n))
    for i in range(n.value):
        win = children[i]
        name = ctypes.c_char_p()
        if X11.XFetchName(dpy, win, ctypes.byref(name)) and name.value:
            if b"SKYLINE" in name.value:
                return win
    return None


def focus(win):
    X11.XSetInputFocus(dpy, win, 1, 0)  # RevertToParent=1, CurrentTime=0
    X11.XFlush(dpy)


def key(name, hold=0.12):
    kc = X11.XKeysymToKeycode(dpy, KEYSYMS[name])
    XTST.XTestFakeKeyEvent(dpy, kc, 1, 0)
    X11.XFlush(dpy)
    time.sleep(hold)
    XTST.XTestFakeKeyEvent(dpy, kc, 0, 0)
    X11.XFlush(dpy)


def hold_key(name, seconds):
    kc = X11.XKeysymToKeycode(dpy, KEYSYMS[name])
    XTST.XTestFakeKeyEvent(dpy, kc, 1, 0)
    X11.XFlush(dpy)
    time.sleep(seconds)
    XTST.XTestFakeKeyEvent(dpy, kc, 0, 0)
    X11.XFlush(dpy)


def shot(path):
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "x11grab",
                    "-video_size", "1280x720", "-framerate", "1",
                    "-i", DISPLAY, "-frames:v", "1", path], check=True)


def main():
    win = find_game_window()
    if not win:
        print("FAIL: game window not found")
        sys.exit(1)
    print(f"game window: {win:#x}")
    focus(win)
    time.sleep(1.0)

    key("Return")          # start from title
    time.sleep(4.5)        # countdown 3.6s -> playing
    hold_key("Right", 1.0)
    hold_key("Up", 1.0)
    hold_key("Left", 0.5)
    hold_key("Down", 1.0)
    key("space")           # dash
    hold_key("w", 0.8)
    hold_key("d", 0.8)
    shot("/tmp/keytest_play.png")
    print("STAGE play: keys sent, screenshot saved")

    key("Escape")          # pause
    time.sleep(0.6)
    shot("/tmp/keytest_pause.png")
    print("STAGE pause: screenshot saved")

    key("Return")          # resume
    time.sleep(1.0)
    key("r")               # restart run
    time.sleep(1.2)
    shot("/tmp/keytest_restart.png")
    print("STAGE restart: screenshot saved")
    print("KEYTEST DONE")


if __name__ == "__main__":
    main()
