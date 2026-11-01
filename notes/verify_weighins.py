import csv,re,requests,urllib.parse,time
H={'User-Agent':'AliArchiveVerifyBot/1.0 (read-only data check)'}
out=[]
for r in csv.DictReader(open('content/weighins.csv')):
  if r['status']!='VERIFIED': continue
  if '/wiki/' not in r['source_url']: out.append((r['fight_no'],r['opponent'],'NON-WIKI SOURCE',r['source_url']));continue
  t=urllib.parse.unquote(r['source_url'].split('/wiki/')[1])
  j=requests.get('https://en.wikipedia.org/w/api.php',params={'action':'query','prop':'revisions','rvprop':'content','rvslots':'main','titles':t,'format':'json','redirects':1},headers=H).json()
  pg=list(j['query']['pages'].values())[0]
  try: w=pg['revisions'][0]['slots']['main']['*']
  except: out.append((r['fight_no'],r['opponent'],'NO PAGE'));continue
  ws=re.findall(r'weight\d?\s*=\s*([^\n|]*)',w)
  nums=[re.findall(r'(\d{3}(?:\.\d+)?)\s*(?:lb|\{\{convert)',x) or re.findall(r'\{\{convert\|(\d{3}(?:\.\d+)?)',x) for x in ws]
  got=[n[0] if n else '?' for n in nums]; raw=[x.strip()[:40] for x in ws]
  ok=r['ali_lb'] in got and r['opponent_lb'] in got
  out.append((r['fight_no'],r['opponent'],r['ali_lb'],r['opponent_lb'],got,'OK' if ok else 'CHECK',raw))
  time.sleep(0.3)
for o in out: print(o)
