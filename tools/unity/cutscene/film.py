import subprocess,json; from playwright.sync_api import sync_playwright
env=json.load(open('env.json')); ff=subprocess.Popen('ffmpeg -y -v error -f image2pipe -framerate 30 -c:v mjpeg -i - -i mix.wav -c:v libx264 -crf 23 -preset veryfast -pix_fmt yuv420p -color_range tv -c:a aac -b:a 192k -shortest -movflags +faststart tmp.mp4'.split(),stdin=subprocess.PIPE)
with sync_playwright() as p:
    b=p.chromium.launch(executable_path='/usr/bin/google-chrome',args=['--allow-file-access-from-files','--no-sandbox']); g=b.new_page(viewport={'width':1920,'height':1080}); g.on('pageerror',lambda m:print('ERR',m)); g.goto('file:///tmp/anime/page.html'); g.evaluate('window.ready'); g.evaluate('e=>setEnv(e)',env)
    for i in range(408): g.evaluate(f'draw({i/30:.5f})'); ff.stdin.write(g.screenshot(type='jpeg',quality=92))
ff.stdin.close(); assert ff.wait()==0
