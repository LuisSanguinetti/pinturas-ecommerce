import http from 'node:http';

const productId = '11111111-1111-1111-1111-111111111111';
const variantId = '22222222-2222-2222-2222-222222222222';
const cartId = '33333333-3333-3333-3333-333333333333';
const cartToken = '44444444-4444-4444-4444-444444444444';

const product = {
  id: productId,
  code: 'PINT-001',
  name: 'Pintura Latex Blanca',
  description: 'Latex interior lavable',
  sectionId: '55555555-5555-5555-5555-555555555555',
  categoryId: null,
  brandId: null,
  basePrice: 1290,
  ivaRate: 0.22,
  imesiRate: 0,
  imageUrl: null,
  minPrice: 1290,
};

const variant = {
  id: variantId,
  productId,
  sku: 'LATEX-4L',
  color: 'Blanco',
  sizeLiters: 4,
  priceOverride: null,
  inStock: true,
};

let cartItems = [];
let currentOrigin = 'http://127.0.0.1:3100';

function send(res, status, body, extraHeaders = {}) {
  res.writeHead(status, {
    'Content-Type': 'application/json',
    'Access-Control-Allow-Origin': currentOrigin,
    'Access-Control-Allow-Credentials': 'true',
    'Access-Control-Allow-Headers': 'Content-Type, Accept, X-Cart-Token, X-Session-Token',
    'Access-Control-Allow-Methods': 'GET, POST, PUT, DELETE, OPTIONS',
    ...extraHeaders,
  });
  res.end(JSON.stringify(body));
}

function readBody(req) {
  return new Promise((resolve) => {
    let raw = '';
    req.on('data', (chunk) => {
      raw += chunk;
    });
    req.on('end', () => resolve(raw ? JSON.parse(raw) : {}));
  });
}

function cart() {
  return {
    id: cartId,
    cartToken,
    items: cartItems,
  };
}

const server = http.createServer(async (req, res) => {
  const url = new URL(req.url ?? '/', 'http://127.0.0.1:5301');
  currentOrigin = req.headers.origin ?? 'http://127.0.0.1:3100';

  if (req.method === 'OPTIONS') {
    send(res, 204, {});
    return;
  }

  if (url.pathname === '/api/health') {
    send(res, 200, { status: 'healthy' });
    return;
  }

  if (url.pathname === '/api/sections') {
    send(res, 200, [{ id: product.sectionId, name: 'Casa', slug: 'casa' }]);
    return;
  }

  if (url.pathname === '/api/products') {
    send(res, 200, { items: [product], page: 1, pageSize: 24, total: 1 });
    return;
  }

  if (url.pathname === `/api/products/${productId}`) {
    send(res, 200, product);
    return;
  }

  if (url.pathname === `/api/products/${productId}/variants`) {
    send(res, 200, [variant]);
    return;
  }

  if (url.pathname === '/api/cart' && req.method === 'GET') {
    send(res, 200, cart());
    return;
  }

  if (url.pathname === '/api/cart/items' && req.method === 'POST') {
    const body = await readBody(req);
    cartItems = [{
      id: '66666666-6666-6666-6666-666666666666',
      variantId: body.variantId,
      productId,
      productName: product.name,
      variantLabel: 'Blanco · 4 L',
      unitPrice: product.basePrice,
      quantity: body.quantity,
      imageUrl: null,
    }];
    send(res, 200, cart());
    return;
  }

  if (url.pathname === '/api/cart/adopt' && req.method === 'POST') {
    send(res, 200, cart());
    return;
  }

  if ((url.pathname === '/api/auth/login' || url.pathname === '/api/auth/register') && req.method === 'POST') {
    send(res, 200, {
      sessionToken: '77777777-7777-7777-7777-777777777777',
      customerId: '88888888-8888-8888-8888-888888888888',
      email: 'comprador@test.com',
      fullName: 'Comprador Test',
    }, {
      'Set-Cookie': 'pinturas-session=77777777-7777-7777-7777-777777777777; HttpOnly; Path=/; SameSite=Lax',
    });
    return;
  }

  if (url.pathname === '/api/orders/checkout' && req.method === 'POST') {
    cartItems = [];
    send(res, 201, {
      id: '99999999-9999-9999-9999-999999999999',
      customerId: '88888888-8888-8888-8888-888888888888',
      status: 1,
      subtotal: product.basePrice,
      discount: 0,
      taxTotal: 283.8,
      total: 1573.8,
      placedAt: new Date().toISOString(),
      deliveryMethod: 0,
      contactPhone: '099 123 456',
      shippingAddress: null,
      shippingCity: null,
      notes: null,
      paymentUrl: null,
    });
    return;
  }

  send(res, 404, { detail: `No mock route for ${req.method} ${url.pathname}` });
});

server.listen(5301, '127.0.0.1');
