const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const http = require('node:http');
const path = require('node:path');

const webDirectory = path.resolve(__dirname, '..', 'src', 'SaudeFacil.WebUI');
const server = spawn('dotnet', ['bin/Debug/net10.0/SaudeFacil.WebUI.dll'], {
    cwd: webDirectory,
    env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development', ASPNETCORE_URLS: 'http://127.0.0.1:0' },
    stdio: ['ignore', 'pipe', 'pipe']
});
let output = '';
server.stdout.on('data', data => { output += data; });
server.stderr.on('data', data => { output += data; });
const stopped = new Promise((resolve, reject) => {
    server.once('error', reject);
    server.once('exit', resolve);
});

function request(port, method, url, headers = {}, body = '', localAddress = '127.0.0.1') {
    return new Promise((resolve, reject) => {
        const req = http.request({ hostname: '127.0.0.1', port, method, path: url, headers, localAddress }, res => {
            let responseBody = '';
            res.setEncoding('utf8');
            res.on('data', chunk => { responseBody += chunk; });
            res.on('end', () => resolve({ status: res.statusCode, headers: res.headers, body: responseBody }));
        });
        req.setTimeout(10000, () => req.destroy(new Error('A requisição excedeu o tempo limite.')));
        req.on('error', reject);
        req.end(body);
    });
}

async function main() {
    try {
        let port;
        for (let attempt = 0; attempt < 120; attempt++) {
            const match = output.match(/Now listening on: http:\/\/127\.0\.0\.1:(\d+)/);
            if (match) { port = Number(match[1]); break; }
            if (server.exitCode !== null) throw new Error(`O site encerrou durante a inicialização:\n${output}`);
            await new Promise(resolve => setTimeout(resolve, 250));
        }
        if (!port) throw new Error(`O site não iniciou a tempo:\n${output}`);

        const login = await request(port, 'GET', '/Conta/Login');
        assert.equal(login.status, 200);
        const input = login.body.match(/<input[^>]*name="__RequestVerificationToken"[^>]*>/);
        assert.ok(input, 'Token antifalsificação não encontrado.');
        const token = input[0].match(/value="([^"]+)"/);
        assert.ok(token, 'Valor do token antifalsificação não encontrado.');
        const cookies = login.headers['set-cookie'];
        assert.ok(cookies && cookies.length, 'Cookie antifalsificação não encontrado.');
        const cookie = cookies.map(value => value.split(';')[0]).join('; ');
        const body = new URLSearchParams({ __RequestVerificationToken: token[1], Email: '', Senha: '' }).toString();
        const headers = { 'Content-Type': 'application/x-www-form-urlencoded', Cookie: cookie };
        for (let i = 0; i < 10; i++) {
            const response = await request(port, 'POST', '/Conta/Login',
                { ...headers, 'X-Forwarded-For': `192.0.2.${i + 1}` }, body);
            assert.equal(response.status, 200);
        }
        const rejected = await request(port, 'POST', '/Conta/Login',
            { ...headers, 'X-Forwarded-For': '192.0.2.11' }, body);
        assert.equal(rejected.status, 429);
        assert.match(rejected.body, /Muitas tentativas de login/);
        assert.ok(Number(rejected.headers['retry-after']) > 0);
        const outroIp = await request(port, 'POST', '/Conta/Login', headers, body, '127.0.0.2');
        assert.equal(outroIp.status, 200);
        assert.equal((await request(port, 'GET', '/Conta/Login')).status, 200);
        assert.equal((await request(port, 'POST', '/Conta/Logout')).status, 400);
        console.log('OK: limite de login aplicado sem afetar outras rotas');
    } finally {
        if (server.exitCode === null) server.kill();
        await stopped;
    }
}

main().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
