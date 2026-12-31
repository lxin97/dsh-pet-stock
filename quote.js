import { request } from 'node:https';

const QUOTE_URL = 'https://qt.gtimg.cn/q=sh000001';
const CACHE_MS = 2000;
const REQUEST_TIMEOUT_MS = 6000;

let cached = null;
let pending = null;

function downloadQuote() {
  return new Promise((resolve, reject) => {
    const req = request(
      QUOTE_URL,
      {
        method: 'GET',
        headers: {
          'User-Agent': 'Mozilla/5.0 (DSH dsh-pet-stock)',
          Referer: 'https://gu.qq.com/',
          'Accept-Encoding': 'identity',
        },
        timeout: REQUEST_TIMEOUT_MS,
      },
      (res) => {
        if (res.statusCode !== 200) {
          res.resume();
          reject(new Error(`quote HTTP ${res.statusCode}`));
          return;
        }
        const chunks = [];
        res.on('data', (chunk) => chunks.push(chunk));
        res.on('end', () => resolve(Buffer.concat(chunks).toString('latin1')));
        res.on('error', reject);
      },
    );
    req.on('timeout', () => req.destroy(new Error('quote timeout')));
    req.on('error', reject);
    req.end();
  });
}

/**
 * Parse the fixed-symbol Tencent quote payload.
 *
 * Only ASCII numeric fields and the timestamp are read, so the response can
 * be viewed as latin1 without decoding the provider's GBK name field.
 */
export function parseQuoteText(text) {
  const hit = /v_sh000001="([^"]*)"/.exec(text);
  if (!hit) throw new Error('unexpected quote payload');
  const fields = hit[1].split('~');
  const stampIndex = fields.findIndex((value) => /^\d{14}$/.test(value));
  if (stampIndex < 28) throw new Error('quote timestamp missing');
  const price = Number(fields[stampIndex - 27]);
  const changePct = Number(fields[stampIndex + 2]);
  if (!Number.isFinite(price) || price <= 0) {
    throw new Error('quote price missing');
  }
  return {
    price,
    changePct: Number.isFinite(changePct) ? changePct : 0,
    quoteTime: fields[stampIndex],
    fetchedAt: Date.now(),
  };
}

export async function getQuote() {
  if (cached && Date.now() < cached.expiresAt) return cached.value;
  if (!pending) {
    pending = downloadQuote()
      .then((payload) => {
        const value = parseQuoteText(payload);
        cached = { value, expiresAt: Date.now() + CACHE_MS };
        return value;
      })
      .finally(() => {
        pending = null;
      });
  }
  return pending;
}
