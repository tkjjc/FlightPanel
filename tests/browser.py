from playwright.sync_api import sync_playwright
from pathlib import Path
import os,subprocess
base=Path(__file__).resolve().parents[1]
exe=base/'dist/FlightPanel/FlightPanel.exe'
p=subprocess.Popen([exe],env={**os.environ,'FP_PORT':'4898','FP_LAN':''},stdout=subprocess.PIPE,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
try:
 url=p.stdout.readline().decode().strip()
 assert url.startswith('http://127.0.0.1:4898/')
 with sync_playwright() as pw:
  b=pw.chromium.launch(channel='chrome')
  errors=[]
  h=b.new_page(viewport={'width':1300,'height':810})
  t=b.new_page(viewport={'width':390,'height':844},has_touch=True)
  for a in (h,t):
   a.set_default_timeout(4500)
   a.on('pageerror',lambda e:errors.append(str(e)))
   a.on('console',lambda m:print(m.text[:200]) if m.type=='error' else None)
  h.goto(url)
  h.locator('.grip').first.wait_for()
  h.wait_for_timeout(420)
  h.screenshot(path=base/'docs/desktop.png')
  h.get_by_text('设备',exact=True).click()
  code=h.locator('.pin').inner_text()
  t.goto(url.split('#')[0])
  t.get_by_label('配对码').fill(code)
  t.get_by_text('申请配对').click()
  h.get_by_text('允许只读').click()
  t.locator('.rotate-hint').wait_for()
  for width,height in [(568,320),(667,375),(780,360),(915,412),(844,390)]:
   t.set_viewport_size({'width':width,'height':height})
   t.get_by_text('GEAR',exact=True).wait_for()
   left,right=[p.bounding_box() for p in t.locator('.pod').all()]
   assert abs(left['y']-right['y'])<2 and left['x']<right['x']
   assert t.evaluate('document.documentElement.scrollWidth<=innerWidth && document.documentElement.scrollHeight<=innerHeight'),(width,height)
   for k in t.locator('.keys button').all():
    box=k.bounding_box()
    assert box['y']+box['height']<=height

  assert t.get_by_text('GEAR',exact=True).is_disabled()
  h.get_by_text('授予控制',exact=True).click()
  t.get_by_text('GEAR',exact=True).click()
  h.locator('output').filter(has_text='GEAR UP').wait_for()
  assert t.locator('output').inner_text().endswith('GEAR UP')
  t.locator('.tabs button[aria-label=下一页]').first.click()
  t.locator('.tabs button[aria-label=下一页]').first.click()
  assert h.get_by_label('左屏').input_value()=='0'
  t.screenshot(path=base/'docs/phone.png',full_page=True)
  h.get_by_text('设备',exact=True).click()
  for w in [320,390,820,960,1300]:
   h.set_viewport_size({'width':w,'height':880})
   assert h.evaluate('document.documentElement.scrollWidth <= innerWidth'),w
   if w<650: h.set_viewport_size({'width':700,'height':w})
   g=h.locator('.grip').first
   box=g.bounding_box()
   x,y=box['x']+box['width']/2,box['y']+box['height']/2
   h.mouse.move(x,y);h.mouse.down();h.mouse.move(x-70,y,steps=4);h.mouse.up()
   assert h.get_by_label('左屏').input_value()=='1'
   h.locator('.tabs button[aria-label=上一页]').first.click()
   if w==820:h.screenshot(path=base/'docs/tablet.png')
  for num in range(11):
   h.get_by_label('右屏').select_option(str(num))
   h.locator('.tabs b').last.wait_for()
  h.get_by_text('模拟场景').click()
  h.get_by_text('护盾告警',exact=True).click()
  t.locator('output').filter(has_text='SHIELD').wait_for()
  h.get_by_text('断连',exact=True).click()
  t.locator('.grip:disabled').first.wait_for(state='attached')
  h.get_by_text('飞行',exact=True).click()
  t.locator('.grip:enabled').first.wait_for(state='attached')
  h.get_by_text('设备',exact=True).click()
  h.get_by_text('撤销',exact=True).click()
  t.get_by_text('申请配对').wait_for()
  assert not errors,errors
  b.close()
 print('Browser OK: pairing, roles, gear, gestures, 11 pages, 5 sizes, alarm, stale, revoke')
finally:
 p.terminate();p.wait()

