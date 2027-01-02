// Serves a web build on this PC only, with the headers that compressed Unity files need.
//   node tools/serve-web.js [folder] [port]      then open http://localhost:8070
const http = require('http');
const fs = require('fs');
const path = require('path');

const root = path.resolve(process.argv[2] || 'C:\\UnityBuilds\\web');
const port = Number(process.argv[3] || 8070);

const types = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript',
  '.wasm': 'application/wasm',
  '.data': 'application/octet-stream',
  '.json': 'application/json',
  '.css': 'text/css',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.ico': 'image/x-icon',
};

function send(response, code, text) {
  response.writeHead(code, { 'Content-Type': 'text/plain' });
  response.end(text);
}

http.createServer((request, response) => {
  let name;
  try { name = decodeURIComponent(new URL(request.url, 'http://localhost').pathname); }
  catch { return send(response, 400, 'Bad address'); }

  let file = path.join(root, name);
  if (file !== root && !file.startsWith(root + path.sep)) return send(response, 403, 'Outside the build folder');
  if (fs.existsSync(file) && fs.statSync(file).isDirectory()) file = path.join(file, 'index.html');
  if (!fs.existsSync(file)) return send(response, 404, 'Not found');

  // Build/web.wasm.br is sent as a wasm file that the browser unpacks itself.
  const headers = { 'Cache-Control': 'no-cache', 'Content-Length': fs.statSync(file).size };
  let plain = file;
  const packed = { '.br': 'br', '.gz': 'gzip' }[path.extname(file)];
  if (packed) {
    headers['Content-Encoding'] = packed;
    plain = file.slice(0, -path.extname(file).length);
  }
  headers['Content-Type'] = types[path.extname(plain)] || 'application/octet-stream';

  response.writeHead(200, headers);
  fs.createReadStream(file).pipe(response);
}).listen(port, '127.0.0.1', () => console.log(`Serving ${root} at http://localhost:${port}`));
