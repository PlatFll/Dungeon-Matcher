"""Build a portable, offline card review directly from the proposals and native art."""
import base64
import json
from html import escape
from pathlib import Path

HERE = Path(__file__).resolve().parent
cards = json.loads((HERE / "cards.json").read_text(encoding="utf-8"))
families = list(dict.fromkeys(card["family"] for card in cards))


def entry(card):
    c = {k: escape(v, quote=True) if isinstance(v, str) else v for k, v in card.items()}
    png = (HERE / "Portraits" / (c["id"] + ".png")).read_bytes()
    picture = "data:image/png;base64," + base64.b64encode(png).decode("ascii")
    pick = '<span class="pick" title="Recommended for the first prototype">First pass</span>' if c["first"] else ""
    return f'''<article data-family="{c['family']}" data-rarity="{c['rarity']}" data-first="{int(c['first'])}">
      <div class="head"><div class="well"><img alt="{c['title']} portrait" width="80" height="80" src="{picture}"></div>
      <div class="identity"><div class="family">{c['family']}</div><h2>{c['title']}</h2>
      <span class="rarity {c['rarity']}">{c['rarity']}</span><span class="theme">{c['theme']}</span></div></div>
      <p class="rule">{c['text']}</p><div class="bottom">{pick}<details><summary>Offer &amp; timing</summary>
      <p><b>Available with</b> {c['gate']}</p><p>{c['note']}</p>
      <a download="{c['id']}.png" href="{picture}">Download native PNG</a></details></div>
      </article>'''


page = """<!doctype html><html lang="en"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1"><title>Dungeon Matcher · Run card workshop</title>
<style>
*{box-sizing:border-box}html{color-scheme:dark}body{background:#13121c;color:#f5f0e6;margin:0;font:16px/1.5 system-ui,sans-serif}
main{max-width:1440px;margin:auto;padding:clamp(16px,4vw,56px)}header{border-bottom:1px solid #4b4057;padding-bottom:20px;margin-bottom:20px}
h1{font:700 clamp(30px,5vw,58px)/1.05 Georgia,serif;letter-spacing:-.035em;margin:6px 0 12px}.brand{color:#e6bc73;font-weight:700}
header p{max-width:78ch;color:#d3ccd9;margin:6px 0}a{color:#edd09c;text-underline-offset:3px}h2{font:700 23px/1.14 Georgia,serif;margin:5px 0 8px}
.filters{display:flex;align-items:flex-end;gap:12px;flex-wrap:wrap}.filters label{font-size:14px;color:#d4c9dc;font-weight:650}
input,select{font:inherit;color:inherit}input[type=search],select{display:block;border:1px solid #61536d;border-radius:6px;background:#23202f;padding:9px 12px;margin-top:4px;min-height:44px;max-width:100%}
.toggle{display:flex;align-items:center;gap:7px;min-height:44px}input[type=checkbox]{width:18px;height:18px;accent-color:#e0b967}
#count{color:#c1b5cb;margin:14px 0}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,285px),1fr));gap:15px;align-items:start}
article{background:#252231;border:1px solid #463d50;border-radius:10px;padding:17px;min-width:0}article[hidden]{display:none}
.head{display:flex;gap:13px;align-items:center}.well{flex:0 0 84px;height:84px;display:grid;place-items:center;border-radius:6px;background:#191822;border:1px solid #4c4356}
img{image-rendering:pixelated;max-width:100%}.family,.theme,.rarity,.pick{font-size:12px}.family,.theme{color:#c5bbd0}.theme{margin-left:8px}
.rarity{font-weight:700}.Common{color:#dddde3}.Uncommon{color:#9fd7a9}.Rare{color:#92c9fc}.Epic{color:#e3a6ff}
.rule{margin:15px 0;min-height:3em}.bottom{border-top:1px solid #443b4c;padding-top:9px}.pick{float:right;margin-top:2px;color:#eaca85}
details{color:#d3c9db;font-size:14px}summary{cursor:pointer;color:#e8dcc7;min-height:27px}details p{margin:8px 0}details b{display:block;color:#eae0ee}
:focus-visible{outline:2px solid #f5cb78;outline-offset:3px}footer{margin:28px 0 0;color:#bdb0c6;font-size:14px}
@media(max-width:550px){main{padding:16px}.filters{gap:8px}.filters label:has(input[type=search]){width:100%}input[type=search]{width:100%}.rule{min-height:0}}
</style></head><body><main><header><div class="brand">Dungeon Matcher</div><h1>Run card workshop</h1>
<p>64 proposed run upgrades with original pixel portraits. Use the first-pass filter to see the 16 candidates recommended for a prototype.</p>
<p><a href="Research.md">Research, example builds and draft odds</a></p></header>
<div class="filters"><label>Find a card<input id="q" type="search" placeholder="Name, effect or mechanic"></label>
<label>Card family<select id="f"><option value="">All families</option>FAMILIES</select></label>
<label>Rarity<select id="r"><option value="">All rarities</option><option>Common</option><option>Uncommon</option><option>Rare</option><option>Epic</option></select></label>
<label class="toggle"><input type="checkbox" id="p"> First pass only</label></div>
<p id="count" aria-live="polite">64 cards</p><section class="grid" aria-label="Card proposals">ENTRIES</section>
<footer>Run-only proposals · one copy per card · tuning values pending playtests. Portraits are 40 × 40 native pixels.</footer></main>
<script>
const fields=['q','f','r','p'].map(id=>document.getElementById(id));
const [query,family,rarity,first]=fields;
const cards=[...document.querySelectorAll('article')].map(el=>[el,el.textContent.toLowerCase()]);
function filter(){
 const needle=query.value.trim().toLowerCase();let count=0;
 for(const [el,words] of cards){
  const show=(!family.value||family.value===el.dataset.family)&&(!rarity.value||rarity.value===el.dataset.rarity)&&(!first.checked||el.dataset.first==='1')&&words.includes(needle);
  el.hidden=!show;if(show)count++;
 }
 document.getElementById('count').textContent=count?count+' of '+cards.length+' cards':'No cards match these filters.';
}
for(const field of fields)field.addEventListener('input',filter);
filter();
</script></body></html>"""
page = page.replace("FAMILIES", "".join(f"<option>{escape(f)}</option>" for f in families))
page = page.replace("ENTRIES", "\n".join(entry(c) for c in cards))
(HERE / "Review.html").write_text(page, encoding="utf-8")
