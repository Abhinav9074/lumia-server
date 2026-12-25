namespace LumiaServer
{
    // File names are only ever inserted with textContent, never as HTML.
    public static class AdminPage
    {
        public const string Html = @"<!doctype html><meta charset=utf-8><meta name=viewport content='width=device-width'>
<title>Lumia Admin</title>
<style>body{font-family:sans-serif;margin:2em;max-width:50em}button,input{font-size:1em;margin:.2em}
li{margin:.3em 0}a{cursor:pointer;color:#06c}</style>
<h1>Lumia Admin</h1>
<form id=login><input id=password type=password placeholder=Password autocomplete=current-password><button>Log in</button></form>
<div id=panel hidden>
<h3 id=where></h3><button id=up>Up</button><button id=mkdir>New folder</button><button id=out>Log out</button>
<p>Upload files <input id=files type=file multiple><br>Upload a folder <input id=folder type=file webkitdirectory></p>
<ul id=list></ul></div>
<p id=message></p>
<p>Websites: put each one in its own folder inside <b>sites</b>, with an index.html. It appears at port 8080 under /sites/name/.</p>
<script>
var path='';
function $(i){return document.getElementById(i)}
function say(t){$('message').textContent=t}
function call(method,url,body){return fetch(url,{method:method,body:body,headers:{'X-Lumia':'1'},credentials:'same-origin'})
 .then(function(r){return r.text().then(function(t){if(r.status==401){$('panel').hidden=true;$('login').hidden=false}
 if(!r.ok)throw new Error(t);return t})})}
function q(p){return '?path='+encodeURIComponent(p)}
function join(n){return path?path+'/'+n:n}
function link(text,action){var a=document.createElement('a');a.textContent=text;a.onclick=action;return a}
function show(){return call('GET','/list'+q(path)).then(function(t){
 $('panel').hidden=false;$('login').hidden=true;$('where').textContent='/'+path;$('list').textContent='';
 t.split('\n').filter(Boolean).forEach(function(row){var f=row.split('\t'),name=f[2],li=document.createElement('li');
  if(f[0]=='D')li.appendChild(link(name+'/',function(){path=join(name);show()}));
  else{var a=document.createElement('a');a.textContent=name+' ('+f[1]+' bytes)';a.href='/download'+q(join(name));li.appendChild(a)}
  if(path){var d=document.createElement('button');d.textContent='Delete';d.onclick=function(){
   if(confirm('Delete '+name+'? This cannot be undone.'))call('DELETE','/entry'+q(join(name))).then(show,fail)};li.appendChild(d)}
  $('list').appendChild(li)})}).catch(fail)}
function fail(e){say(e.message)}
function upload(input){if(!path){say('Open sites or files first');return}
 var all=Array.prototype.slice.call(input.files),i=0;
 (function next(){if(i>=all.length){input.value='';say('Uploaded '+all.length);show();return}
  var f=all[i++];say('Uploading '+i+' of '+all.length);
  call('PUT','/upload'+q(join(f.webkitRelativePath||f.name)),f).then(next,fail)})()}
$('files').onchange=function(){upload(this)};$('folder').onchange=function(){upload(this)};
$('login').onsubmit=function(e){e.preventDefault();call('POST','/login',$('password').value)
 .then(function(){$('password').value='';say('');show()},fail)};
$('up').onclick=function(){path=path.split('/').slice(0,-1).join('/');show()};
$('mkdir').onclick=function(){var n=prompt('Folder name');if(n&&path)call('POST','/folder'+q(join(n))).then(show,fail)};
$('out').onclick=function(){call('POST','/logout').then(function(){location.reload()},fail)};
show().then(function(){if($('panel').hidden)say('')});
</script>";
    }
}
