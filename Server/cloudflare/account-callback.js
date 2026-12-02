// No session tokens are sent to this page. The code can only be exchanged
// by the game instance holding the matching PKCE verifier.
export function accountCallback() {
  return new Response(`<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Sky Marbles — Sign in</title>
<style>body{background:#091121;color:#fff1d6;font:18px monospace;display:grid;place-items:center;min-height:95vh;margin:0}main{margin:20px;padding:28px;border:3px solid #b9dce3;max-width:560px;background:#111b30}h1{color:#f3a8c4}textarea{box-sizing:border-box;width:100%;padding:14px;background:#091121;color:#fff1d6;border:2px solid #b9dce3;font:16px monospace;resize:none}button{font:18px monospace;background:#f3a8c4;color:#091121;padding:12px;border:0;margin-top:16px}</style>
<main><h1>SKY MARBLES</h1><h2 id="title">COMPLETE SIGN IN</h2><p id="help">Copy this return code, go back to the game, and paste it in the verification field.</p><textarea id="code" readonly aria-label="Google return code" rows="3"></textarea><button id="copy">COPY RETURN CODE</button><p id="status">The code expires shortly. Do not share it.</p></main>
<script>
const params=new URLSearchParams(location.search);const code=params.get('code');
history.replaceState(null,'',location.pathname);
if(code && /^[a-zA-Z0-9_.-]{10,2048}$/.test(code)){document.getElementById('code').value=code;document.getElementById('copy').onclick=async()=>{try{await navigator.clipboard.writeText(code);document.getElementById('status').textContent='Copied! Return to Sky Marbles.'}catch{document.getElementById('code').select();document.getElementById('status').textContent='Select and copy the code manually.'}}}
else{document.getElementById('title').textContent='SIGN IN NOT COMPLETED';document.getElementById('help').textContent='Return to the game and start Google sign-in again.';document.getElementById('code').hidden=true;document.getElementById('copy').hidden=true;document.getElementById('status').textContent=''}
</script></html>`, {headers:{'Content-Type':'text/html; charset=utf-8','Cache-Control':'no-store','Referrer-Policy':'no-referrer','X-Content-Type-Options':'nosniff','Content-Security-Policy':"default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'"}});
}
