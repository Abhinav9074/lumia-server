namespace LumiaServer
{
    // File names are only ever inserted with textContent, never as HTML.
    public static class AdminPage
    {
        public const string Html = @"<!doctype html><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'>
<title>Lumia Admin</title>
<style>
:root{--bg:#f4f5f7;--card:#fff;--text:#1c1e21;--dim:#6b7280;--line:#e5e7eb;--accent:#0067c0}
@media(prefers-color-scheme:dark){:root{--bg:#111214;--card:#1b1d21;--text:#e8eaed;--dim:#9aa0a6;--line:#2c2f34;--accent:#4aa8ff}}
*{box-sizing:border-box}[hidden]{display:none!important}
body{font:15px/1.4 -apple-system,Segoe UI,sans-serif;margin:0;background:var(--bg);color:var(--text)}
main{max-width:760px;margin:0 auto;padding:24px 16px}
h1{font-size:22px;margin:0}header{display:flex;justify-content:space-between;align-items:center;margin-bottom:16px}
.card{background:var(--card);border:1px solid var(--line);border-radius:12px;padding:16px;margin-bottom:12px}
button,.button,input[type=password]{font:inherit;border:1px solid var(--line);border-radius:8px;padding:8px 14px;background:var(--card);color:var(--text);cursor:pointer}
.primary{background:var(--accent);border-color:var(--accent);color:#fff}
#login{max-width:340px;margin:60px auto;display:flex;flex-direction:column;gap:10px}
.bar{display:flex;flex-wrap:wrap;gap:8px;align-items:center}
#crumbs{flex:1;font-weight:600;min-width:120px}#crumbs a{color:var(--accent);cursor:pointer}
.row{display:flex;align-items:center;gap:10px;padding:10px 4px;border-top:1px solid var(--line)}
.row .name{flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;color:var(--text);text-decoration:none;cursor:pointer}
.row .size{color:var(--dim);font-size:13px}.row button{padding:4px 10px;color:#d93025}
#drop.over{outline:2px dashed var(--accent)}
.empty,.hint{color:var(--dim)}.hint{font-size:13px}
#message{position:fixed;left:50%;bottom:20px;transform:translateX(-50%);background:var(--text);color:var(--bg);padding:8px 16px;border-radius:20px}
#message:empty{display:none}
</style>
<main>
<form id=login class=card><h1>Lumia Admin</h1><input id=password type=password placeholder=Password autocomplete=current-password required><button class=primary>Log in</button></form>
<div id=panel hidden>
<header><h1>Lumia Admin</h1><button id=out>Log out</button></header>
<div class='card bar'><div id=crumbs></div><button id=mkdir>New folder</button>
<label class=button>Upload folder<input id=folder type=file webkitdirectory hidden></label>
<label class='button primary'>Upload files<input id=files type=file multiple hidden></label></div>
<div id=drop class=card><div id=list></div></div>
<p class=hint>You can drag files onto the list. To publish a website, put its folder, with an index.html, inside <b>sites</b>. It appears on port 8080 at /sites/name/.</p>
</div>
</main>
<div id=message></div>
<script>
var path='',timer;
function $(i){return document.getElementById(i)}
function el(tag,cls,text){var e=document.createElement(tag);if(cls)e.className=cls;if(text)e.textContent=text;return e}
function say(t){clearTimeout(timer);$('message').textContent=t;timer=setTimeout(function(){$('message').textContent=''},4000)}
function signedIn(yes){$('panel').hidden=!yes;$('login').hidden=yes}
function call(method,url,body){return fetch(url,{method:method,body:body,headers:{'X-Lumia':'1'},credentials:'same-origin'})
 .then(function(r){return r.text().then(function(t){if(r.status==401)signedIn(false);if(!r.ok)throw new Error(t);return t})})}
function fail(e){say(e.message)}
function q(p){return '?path='+encodeURIComponent(p)}
function join(n){return path?path+'/'+n:n}
function size(b){var u=['B','KB','MB','GB'],i=0;while(b>=1024&&i<3){b/=1024;i++}return (i?b.toFixed(1):b)+' '+u[i]}
function go(p){path=p;show()}
function crumbs(){var c=$('crumbs');c.textContent='';var parts=path?path.split('/'):[];
 ['Home'].concat(parts).forEach(function(n,i){if(i)c.appendChild(document.createTextNode(' / '));
  var a=el('a','',n);a.onclick=function(){go(parts.slice(0,i).join('/'))};c.appendChild(a)})}
function show(){return call('GET','/list'+q(path)).then(function(t){
 signedIn(true);crumbs();var list=$('list');list.textContent='';
 var rows=t.split('\n').filter(Boolean);if(!rows.length)list.appendChild(el('div','empty','This folder is empty.'));
 rows.forEach(function(row){var f=row.split('\t'),dir=f[0]=='D',name=f[2],line=el('div','row');
  line.appendChild(el('span','',dir?'\uD83D\uDCC1':'\uD83D\uDCC4'));
  var a=el('a','name',name);if(dir)a.onclick=function(){go(join(name))};else a.href='/download'+q(join(name));line.appendChild(a);
  if(!dir)line.appendChild(el('span','size',size(+f[1])));
  if(path){var d=el('button','','Delete');d.onclick=function(){
   if(confirm('Delete '+name+'? This cannot be undone.'))call('DELETE','/entry'+q(join(name))).then(show,fail)};line.appendChild(d)}
  list.appendChild(line)})}).catch(fail)}
function upload(chosen){if(!path){say('Open sites or files first');return}
 var all=Array.prototype.slice.call(chosen),i=0,base=path;
 (function next(){if(i>=all.length){say('Uploaded '+all.length);show();return}
  var f=all[i++];say('Uploading '+i+' of '+all.length+'...');
  call('PUT','/upload'+q(base+'/'+(f.webkitRelativePath||f.name)),f).then(next,fail)})()}
$('files').onchange=$('folder').onchange=function(){upload(this.files);this.value=''};
var drop=$('drop');
drop.ondragover=function(e){e.preventDefault();drop.classList.add('over')};
drop.ondragleave=function(){drop.classList.remove('over')};
drop.ondrop=function(e){e.preventDefault();drop.classList.remove('over');upload(e.dataTransfer.files)};
$('login').onsubmit=function(e){e.preventDefault();call('POST','/login',$('password').value)
 .then(function(){$('password').value='';show()},fail)};
$('mkdir').onclick=function(){if(!path){say('Open sites or files first');return}
 var n=prompt('Folder name');if(n)call('POST','/folder'+q(join(n))).then(show,fail)};
$('out').onclick=function(){call('POST','/logout').then(function(){location.reload()},fail)};
show().then(function(){$('message').textContent=''});
</script>";
    }
}
