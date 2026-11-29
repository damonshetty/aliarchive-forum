import sys,asyncio
from playwright.async_api import async_playwright
B=__import__("os").environ.get("ALIARCHIVE_BASE", "https://aliarchive.org")
async def main(tag,paths):
  async with async_playwright() as p:
    b=await p.chromium.launch(executable_path="/usr/bin/google-chrome")
    for dev,vp,mob in [("desk",{"width":1366,"height":900},False),("mob",{"width":390,"height":844},True)]:
      c=await b.new_context(viewport=vp,is_mobile=mob,has_touch=mob,device_scale_factor=1)
      pg=await c.new_page(); errs=[]; pg.on("pageerror",lambda e:errs.append(str(e)))
      for name,path in paths:
        await pg.goto(B+path,wait_until="load"); await pg.wait_for_timeout(4000)
        await pg.screenshot(path=f"screens/{tag}-{name}-{dev}.png",full_page=("full" in tag))
      print(dev,errs)
    await b.close()
args=sys.argv[2:]; asyncio.run(main(sys.argv[1],[(a.split('=')[0],a.split('=',1)[1]) for a in args]))
