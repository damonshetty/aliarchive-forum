import asyncio,json
from playwright.async_api import async_playwright
B=__import__("os").environ.get("ALIARCHIVE_BASE", "https://aliarchive.org")
pages=[81,82,83,84,85,86,87,99,100,101,102,103,104,68,98]
async def main():
  async with async_playwright() as p:
    b=await p.chromium.launch()
    res={}
    for vp,name in [({'width':390,'height':844},'mobile'),({'width':1366,'height':900},'desktop')]:
      ctx=await b.new_context(viewport=vp,user_agent='Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/153.0.0.0 Safari/537.36')
      for t in pages:
        pg=await ctx.new_page(); errs=[]
        pg.on('pageerror',lambda e,errs=errs: errs.append('pageerror: '+str(e)[:200]))
        pg.on('console',lambda m,errs=errs: m.type=='error' and errs.append('console: '+m.text[:200]))
        await pg.goto(f'{B}/t/{t}',wait_until='load',timeout=60000)
        await pg.wait_for_timeout(5000)
        await pg.wait_for_timeout(1500)
        title=await pg.title()
        # click first visible button inside custom components
        clicks=0
        for sel in ['.aa-btn','button[class*=aa-]','.cooked button']:
          els=await pg.query_selector_all(sel)
          for e in els[:3]:
            try:
              if await e.is_visible(): await e.click(timeout=2000); clicks+=1; await pg.wait_for_timeout(400)
            except Exception as ex: errs.append('click: '+str(ex)[:100])
          if clicks: break
        small=await pg.evaluate("""()=>[...document.querySelectorAll('.cooked button,.aa-btn')].filter(e=>{const r=e.getBoundingClientRect();return r.width>0&&(r.height<44)}).map(e=>(e.className||e.tagName)+':'+Math.round(e.getBoundingClientRect().height)).slice(0,5)""")
        noalt=await pg.evaluate("()=>[...document.querySelectorAll('img:not([alt])')].length")
        res[f'{name} /t/{t}']={'title':title,'errors':errs,'clicks':clicks,'small_targets':small,'img_no_alt':noalt}
        if name=='mobile' and t in (81,103): await pg.screenshot(path=f'notes/shot-{t}-mobile.png')
        await pg.close()
    json.dump(res,open('notes/jscheck-2026-11-01.json','w'),indent=1)
    for k,v in res.items():
      if v['errors'] or v['small_targets'] or v['img_no_alt'] or not v['clicks']: print(k,v)
asyncio.run(main())
