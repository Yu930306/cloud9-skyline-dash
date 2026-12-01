#!/usr/bin/env bash
# Record SKYLINE DASH demo video: title -> countdown -> full 60s run -> game over.
# Usage: bash tools/record_video.sh
set -u
cd ~/workspace/bounty-hunt-2026-11-29/doing/cloud9-minigame
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
export DISPLAY=:99
GODOT=~/workspace/.godot-bin-mono/Godot_v4.3-stable_mono_linux_x86_64/Godot_v4.3-stable_mono_linux.x86_64

Xvfb :99 -screen 0 1280x720x24 -nolisten tcp > /tmp/xvfb99.log 2>&1 &
XVFB_PID=$!
sleep 2

"$GODOT" --path . -- --demo > /tmp/video-run.log 2>&1 &
GAME_PID=$!
sleep 1

mkdir -p build
# Record 84 s: ~4 s title + 3.6 s countdown + 60 s run + game-over + restart.
ffmpeg -y -v error -f x11grab -video_size 1280x720 -framerate 30 -i :99 -t 84 -c:v libx264 -preset veryfast -crf 20 -pix_fmt yuv420p /tmp/skyline-raw.mkv
kill $GAME_PID 2>/dev/null
kill $XVFB_PID 2>/dev/null
wait 2>/dev/null

# Post: trim to 80 s, loop the game's own music under it (no burned-in text:
# the game's own title panel is the title card).
ffmpeg -y -v error -i /tmp/skyline-raw.mkv -stream_loop -1 -i assets/audio/music.wav \
  -filter_complex "[0:v]trim=0:80,setpts=PTS-STARTPTS[v]" \
  -map "[v]" -map 1:a -t 80 -c:v libx264 -preset veryfast -crf 20 -pix_fmt yuv420p \
  -c:a aac -b:a 128k -af "volume=0.35" -shortest build/skyline-dash-demo.mp4

ffprobe -v error -show_entries format=duration,size -of default=nw=1 build/skyline-dash-demo.mp4
grep -E 'SKYLINE|SELFTEST' /tmp/video-run.log | grep -v Unreferenced | head -5
echo VIDEO_DONE
