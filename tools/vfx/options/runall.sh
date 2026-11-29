cd /tmp/claude-0/vfx
run(){ blender -b -P scene.py -- $1 $2 out/$1_$2 > log_$1_$2.txt 2>&1; ffmpeg -y -loglevel error -framerate 24 -i out/$1_$2/f%04d.png -vf "fps=24,scale=720:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer:bayer_scale=3" out/$1_$2.gif; echo done $1 $2; }
(run game none; run fissure none; run glow none; run plates none; run fissure hydra) &
(run fissure tips; run fissure crown; run fissure pillar; run glow crystal) &
wait
