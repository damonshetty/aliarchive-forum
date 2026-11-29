#!/bin/bash
# usage: perf/lh.sh <tag>
cd "$(dirname "$0")"; export CHROME_PATH=/usr/bin/google-chrome
for p in "home=/" "fight=/t/34" "quiz=/t/82"; do n=${p%%=*}; u=${ALIARCHIVE_BASE:-https://aliarchive.org}${p#*=}
 for f in mobile desktop; do
  extra=""; [ $f = desktop ] && extra="--preset=desktop"
  lighthouse "$u" $extra --quiet --chrome-flags="--headless=new --no-sandbox" --only-categories=performance,accessibility,best-practices,seo --output=json --output-path=$1-$n-$f.json >/dev/null 2>&1
  python3 -c "import json;j=json.load(open('$1-$n-$f.json'));c=j['categories'];a=j['audits'];print('$n $f',' '.join(f\"{k[:4]}={round(v['score']*100)}\" for k,v in c.items()),'LCP',a['largest-contentful-paint']['displayValue'],'TBT',a['total-blocking-time']['displayValue'],'bytes',a['total-byte-weight']['displayValue'])"
 done; done
