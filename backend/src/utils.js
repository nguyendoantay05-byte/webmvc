const crypto = require('node:crypto');

function generateToken(bytes = 24) {
  return crypto.randomBytes(bytes).toString('hex');
}

function hashPassword(password, salt = crypto.randomBytes(16).toString('hex')) {
  const derivedKey = crypto.scryptSync(password, salt, 64).toString('hex');
  return `${salt}:${derivedKey}`;
}

function verifyPassword(password, storedHash = '') {
  const [salt, hash] = storedHash.split(':');

  if (!salt || !hash) {
    return false;
  }

  const derivedKey = crypto.scryptSync(password, salt, 64).toString('hex');
  return crypto.timingSafeEqual(Buffer.from(hash, 'hex'), Buffer.from(derivedKey, 'hex'));
}

function escapeHtml(value = '') {
  return String(value).replace(/[&<>"']/g, (character) => {
    const entities = {
      '&': '&amp;',
      '<': '&lt;',
      '>': '&gt;',
      '"': '&quot;',
      "'": '&#39;',
    };

    return entities[character];
  });
}

function formatCurrency(value = 0) {
  return new Intl.NumberFormat('vi-VN', {
    style: 'currency',
    currency: 'VND',
    maximumFractionDigits: 0,
  }).format(Number(value || 0));
}

function formatDateTime(value) {
  if (!value) {
    return '--';
  }

  const normalized = String(value).includes('T') ? value : String(value).replace(' ', 'T');
  const date = new Date(normalized);

  if (Number.isNaN(date.getTime())) {
    return String(value).replace('T', ' ');
  }

  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
    timeStyle: 'short',
  }).format(date);
}

function formatDate(value) {
  if (!value) {
    return '--';
  }

  const normalized = String(value).includes('T') ? value : String(value).replace(' ', 'T');
  const date = new Date(normalized);

  if (Number.isNaN(date.getTime())) {
    return String(value).slice(0, 10);
  }

  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
  }).format(date);
}

function toDateTimeLocalValue(date) {
  const value = date instanceof Date ? date : new Date(date);
  const pad = (number) => String(number).padStart(2, '0');

  return `${value.getFullYear()}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}T${pad(value.getHours())}:${pad(value.getMinutes())}`;
}

function parseCookies(request) {
  const header = request.headers.cookie || '';

  return header.split(';').reduce((cookies, pair) => {
    const [rawName, ...rawValue] = pair.trim().split('=');

    if (!rawName) {
      return cookies;
    }

    cookies[rawName] = decodeURIComponent(rawValue.join('='));
    return cookies;
  }, {});
}

function setCookie(response, name, value, options = {}) {
  const {
    httpOnly = true,
    maxAge,
    path = '/',
    sameSite = 'Lax',
  } = options;

  const parts = [`${name}=${encodeURIComponent(value)}`, `Path=${path}`, `SameSite=${sameSite}`];

  if (httpOnly) {
    parts.push('HttpOnly');
  }

  if (typeof maxAge === 'number') {
    parts.push(`Max-Age=${maxAge}`);
  }

  const existing = response.getHeader('Set-Cookie');
  const nextValue = parts.join('; ');

  if (!existing) {
    response.setHeader('Set-Cookie', nextValue);
    return;
  }

  if (Array.isArray(existing)) {
    response.setHeader('Set-Cookie', [...existing, nextValue]);
    return;
  }

  response.setHeader('Set-Cookie', [existing, nextValue]);
}

function clearCookie(response, name) {
  setCookie(response, name, '', {
    maxAge: 0,
  });
}

function collectRequestBody(request) {
  return new Promise((resolve, reject) => {
    const chunks = [];

    request.on('data', (chunk) => {
      chunks.push(chunk);
    });

    request.on('end', () => {
      resolve(Buffer.concat(chunks).toString('utf8'));
    });

    request.on('error', reject);
  });
}

async function parseFormBody(request) {
  const rawBody = await collectRequestBody(request);
  const params = new URLSearchParams(rawBody);
  const body = {};

  for (const [key, value] of params.entries()) {
    if (body[key] === undefined) {
      body[key] = value;
      continue;
    }

    if (Array.isArray(body[key])) {
      body[key].push(value);
      continue;
    }

    body[key] = [body[key], value];
  }

  return body;
}

function redirect(response, location, statusCode = 303) {
  response.writeHead(statusCode, {
    Location: location,
  });
  response.end();
}

function buildMessageUrl(path, message, type = 'success') {
  const separator = path.includes('?') ? '&' : '?';
  return `${path}${separator}message=${encodeURIComponent(message)}&type=${encodeURIComponent(type)}`;
}

function redirectWithMessage(response, path, message, type = 'success') {
  redirect(response, buildMessageUrl(path, message, type));
}

function normalizeToArray(value) {
  if (value === undefined || value === null || value === '') {
    return [];
  }

  return Array.isArray(value) ? value : [value];
}

function todayKey() {
  return toDateTimeLocalValue(new Date()).slice(0, 10);
}

function notEmpty(value) {
  return String(value || '').trim();
}

module.exports = {
  buildMessageUrl,
  clearCookie,
  escapeHtml,
  formatCurrency,
  formatDate,
  formatDateTime,
  generateToken,
  hashPassword,
  normalizeToArray,
  notEmpty,
  parseCookies,
  parseFormBody,
  redirect,
  redirectWithMessage,
  setCookie,
  toDateTimeLocalValue,
  todayKey,
  verifyPassword,
};
