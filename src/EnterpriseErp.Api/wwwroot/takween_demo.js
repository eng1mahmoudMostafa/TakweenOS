/* TakweenOS browser demo backend.
   Activates automatically when the real .NET API is unreachable
   (e.g. when the UI is served by a static host like GitHub Pages).
   Data is stored in this browser only (localStorage). */
(function () {
  'use strict';
  var DB_KEY = 'takween_demo_db_v1';

  function nowStamp() {
    var d = new Date();
    function p(x) { return x < 10 ? '0' + x : '' + x; }
    return '' + d.getUTCFullYear() + p(d.getUTCMonth() + 1) + p(d.getUTCDate()) +
      p(d.getUTCHours()) + p(d.getUTCMinutes()) + p(d.getUTCSeconds());
  }

  async function hashPassword(plain) {
    var data = new TextEncoder().encode('TK_SALT_' + plain);
    var digest = await crypto.subtle.digest('SHA-256', data);
    var b64 = btoa(String.fromCharCode.apply(null, new Uint8Array(digest)));
    return b64;
  }

  function newDb() {
    var db = {
      users: [], settings: null, branches: [], warehouses: [], products: [],
      parties: [], invoices: [], treasuries: [], treasuryTransactions: [],
      transfers: [], notifications: [], auditLogs: []
    };
    return db;
  }

  async function seed(db) {
    db.users.push({
      id: crypto.randomUUID(),
      fullName: 'مدير النظام - تكوين',
      email: 'admin',
      passwordHash: await hashPassword('admin123'),
      role: 'Admin',
      allowedModules: 'all',
      createdAt: new Date().toISOString()
    });
    db.settings = {
      id: 1, companyName: 'TakweenOS', currency: 'EGP', defaultTaxRate: 14,
      taxNumber: null, commercialRegister: null, phone: null, address: null,
      invoiceFooter: 'نظام إدارة المؤسسات المتكامل - تكوين'
    };
    var mainBranch = { id: crypto.randomUUID(), name: 'الفرع الرئيسي', code: 'HQ-01' };
    db.branches.push(mainBranch);
    db.warehouses.push({ id: crypto.randomUUID(), name: 'المخزن الرئيسي', branchId: mainBranch.id });
    db.treasuries.push({ id: crypto.randomUUID(), name: 'الخزينة الرئيسية', currentBalance: 10000 });
  }

  var dbCache = null;

  function loadDb() {
    if (dbCache) return dbCache;
    var raw = null;
    try { raw = localStorage.getItem(DB_KEY); } catch (e) { /* ignore */ }
    if (raw) {
      try { dbCache = JSON.parse(raw); } catch (e) { dbCache = null; }
    }
    if (!dbCache) dbCache = newDb();
    return dbCache;
  }

  function saveDb() {
    try { localStorage.setItem(DB_KEY, JSON.stringify(dbCache)); } catch (e) { /* ignore */ }
  }

  // Keep demo data alive when the UI idle-timer clears localStorage
  var _clear = localStorage.clear ? localStorage.clear.bind(localStorage) : null;
  if (_clear) {
    localStorage.clear = function () {
      var snap = null;
      try { snap = localStorage.getItem(DB_KEY); } catch (e) { /* ignore */ }
      _clear();
      if (snap !== null) { try { localStorage.setItem(DB_KEY, snap); } catch (e) { /* ignore */ } }
    };
  }
  var _remove = localStorage.removeItem.bind(localStorage);
  localStorage.removeItem = function (k) {
    _remove(k);
    if (k === DB_KEY) { /* demo db may be re-created on next load */ }
  };

  function audit(action, entity, details) {
    var d = loadDb();
    d.auditLogs.push({
      id: d.auditLogs.length + 1, action: action, entityName: entity,
      details: details, timestamp: new Date().toISOString()
    });
  }

  function ok(body) {
    return new Response(JSON.stringify(body), {
      status: 200, headers: { 'Content-Type': 'application/json' }
    });
  }
  function fail(status, message) {
    return new Response(JSON.stringify({ message: message }), {
      status: status, headers: { 'Content-Type': 'application/json' }
    });
  }
  function money(n) {
    return Number(n).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  function userPublic(u) {
    return { id: u.id, fullName: u.fullName, email: u.email, role: u.role, allowedModules: u.allowedModules };
  }

  // ---- AUTH ----
  async function authHandlers(method, path, body) {
    var d = loadDb();
    if (method === 'POST' && path === '/api/auth/login') {
      var id = (body.email || body.userName || body.username || '').trim().toLowerCase();
      if (!id || !body.password) return fail(400, 'يرجى إدخال اسم المستخدم وكلمة المرور');
      var hash = await hashPassword(body.password);
      var u = d.users.find(function (x) { return x.email.toLowerCase() === id && x.passwordHash === hash; });
      if (!u) return fail(401, 'بيانات الدخول غير صحيحة');
      return ok({ token: 'demo-token-' + Date.now(), user: userPublic(u) });
    }
    if (method === 'GET' && path === '/api/auth/users') {
      return ok(d.users.map(userPublic));
    }
    if (method === 'POST' && path === '/api/auth/users') {
      if (!body.email || !body.password) return fail(400, 'جميع الحقول مطلوبة');
      var em = body.email.trim().toLowerCase();
      if (d.users.some(function (x) { return x.email.toLowerCase() === em; })) return fail(400, 'اسم المستخدم مسجل مسبقاً');
      var nu = {
        id: crypto.randomUUID(), fullName: (body.fullName || '').trim(), email: body.email.trim(),
        passwordHash: await hashPassword(body.password), role: body.role || 'Operator',
        allowedModules: body.allowedModules || '', createdAt: new Date().toISOString()
      };
      d.users.push(nu); saveDb();
      return ok({ message: 'تم إضافة المستخدم بنجاح', id: nu.id });
    }
    if (method === 'PUT' && path === '/api/auth/permissions') {
      var pu = d.users.find(function (x) { return x.id === body.userId; });
      if (!pu) return fail(404, 'المستخدم غير موجود');
      pu.role = body.role; pu.allowedModules = body.allowedModules; saveDb();
      return ok({ message: 'تم تحديث الصلاحيات بنجاح' });
    }
    if (method === 'PUT' && path === '/api/auth/change-password') {
      var cu = d.users.find(function (x) { return x.id === body.userId; });
      if (!cu) return fail(404, 'المستخدم غير موجود');
      if (!body.newPassword || body.newPassword.length < 6) return fail(400, 'كلمة المرور يجب ألا تقل عن 6 أحرف');
      cu.passwordHash = await hashPassword(body.newPassword); saveDb();
      return ok({ message: 'تم تغيير كلمة المرور بنجاح' });
    }
    if (method === 'PUT' && path === '/api/auth/update-user') {
      var u2 = d.users.find(function (x) { return x.id === body.userId; });
      if (!u2) return fail(404, 'المستخدم غير موجود');
      if (body.fullName) u2.fullName = body.fullName.trim();
      if (body.email) u2.email = body.email.trim(); saveDb();
      return ok({ message: 'تم تحديث بيانات الحساب بنجاح' });
    }
    return null;
  }

  // ---- ENTERPRISE (part 1: dashboard/settings/branches/warehouses) ----
  function enterpriseHandlers1(method, path, body) {
    var d = loadDb();
    if (method === 'GET' && path === '/api/enterprise/dashboard') {
      var totalSales = d.invoices.filter(function (i) { return i.invoiceType === 'Sale'; })
        .reduce(function (s, i) { return s + Number(i.totalAmount || 0); }, 0);
      var totalPurchases = d.invoices.filter(function (i) { return i.invoiceType === 'Purchase'; })
        .reduce(function (s, i) { return s + Number(i.totalAmount || 0); }, 0);
      var treasuryBalance = d.treasuries.reduce(function (s, t) { return s + Number(t.currentBalance || 0); }, 0);
      var productsCount = d.products.length;
      var lowStockCount = d.products.filter(function (p) { return Number(p.stockQuantity) <= Number(p.reorderLevel || 0); }).length;
      var recentLogs = d.auditLogs.slice().reverse().slice(0, 10).map(function (l) {
        return { id: l.id, action: l.action, entityName: l.entityName, details: l.details, timestamp: l.timestamp };
      });
      return ok({ totalSales: totalSales, totalPurchases: totalPurchases, treasuryBalance: treasuryBalance, productsCount: productsCount, lowStockCount: lowStockCount, recentLogs: recentLogs });
    }
    if (method === 'GET' && path === '/api/enterprise/settings') {
      return ok(d.settings || { companyName: 'TakweenOS', currency: 'EGP', defaultTaxRate: 14, taxNumber: '', phone: '', address: '', invoiceFooter: '' });
    }
    if (method === 'PUT' && path === '/api/enterprise/settings') {
      var s = d.settings || {};
      ['companyName','currency','defaultTaxRate','taxNumber','commercialRegister','phone','address','invoiceFooter'].forEach(function (k) { if (body[k] !== undefined) s[k] = body[k]; });
      d.settings = s; saveDb();
      return ok(s);
    }
    if (method === 'GET' && path === '/api/enterprise/branches') {
      return ok(d.branches.map(function (b) { return { id: b.id, name: b.name, code: b.code || null }; }));
    }
    if (method === 'POST' && path === '/api/enterprise/branches') {
      var nb = { id: crypto.randomUUID(), name: (body.name || '').trim(), code: (body.code || '').trim() || null };
      d.branches.push(nb);
      audit('Create', 'Branch', 'إضافة فرع ' + nb.name); saveDb();
      return ok(nb);
    }
    if (method === 'GET' && path === '/api/enterprise/warehouses') {
      return ok(d.warehouses.map(function (w) {
        var br = d.branches.find(function (b) { return b.id === w.branchId; });
        return { id: w.id, name: w.name, branchId: w.branchId, branch: br ? { id: br.id, name: br.name, code: br.code || null } : null };
      }));
    }
    if (method === 'POST' && path === '/api/enterprise/warehouses') {
      var nw = { id: crypto.randomUUID(), name: (body.name || '').trim(), branchId: body.branchId || null };
      d.warehouses.push(nw);
      audit('Create', 'Warehouse', 'إضافة مخزن ' + nw.name); saveDb();
      return ok(nw);
    }
    return null;
  }

  // ---- ENTERPRISE (part 2: treasuries/transactions/transfers) ----
  function enterpriseHandlers2(method, path, body) {
    var d = loadDb();
    if (method === 'GET' && path === '/api/enterprise/treasuries') {
      return ok(d.treasuries);
    }
    if (method === 'GET' && path === '/api/enterprise/treasury-transactions') {
      return ok(d.treasuryTransactions.slice().sort(function (a, b) { return b.transactionDate > a.transactionDate ? 1 : -1; }));
    }
    if (method === 'POST' && path === '/api/enterprise/treasury-transactions') {
      var tr = d.treasuries.find(function (x) { return x.id === body.treasuryId; });
      if (!tr) return fail(400, 'الخزينة غير موجودة');
      var t = {
        id: crypto.randomUUID(),
        voucherNumber: 'VCH-' + nowStamp(),
        transactionType: body.transactionType,
        treasuryId: tr.id,
        partyId: body.partyId || null,
        partyName: null,
        amount: Number(body.amount) || 0,
        notes: body.notes || null,
        transactionDate: new Date().toISOString()
      };
      if (t.partyId) {
        var party = d.parties.find(function (x) { return x.id === t.partyId; });
        if (party) {
          t.partyName = party.name;
          party.currentBalance = Number(party.currentBalance || 0) + (t.transactionType === 'Receipt' ? -t.amount : t.amount);
        }
      }
      if (t.transactionType === 'Receipt') {
        tr.currentBalance = Number(tr.currentBalance || 0) + t.amount;
      } else {
        if (Number(tr.currentBalance || 0) < t.amount) return fail(400, 'رصيد الخزينة غير كافٍ لإتمام الصرف');
        tr.currentBalance = Number(tr.currentBalance || 0) - t.amount;
      }
      d.treasuryTransactions.push(t);
      audit(t.transactionType, 'Treasury', 'سند ' + t.voucherNumber + ' بمبلغ ' + t.amount); saveDb();
      return ok(t);
    }
    if (method === 'GET' && path === '/api/enterprise/transfers') {
      return ok(d.transfers.slice().reverse().map(function (t) {
        var fw = d.warehouses.find(function (w) { return w.id === t.fromWarehouseId; });
        var tw = d.warehouses.find(function (w) { return w.id === t.toWarehouseId; });
        return {
          id: t.id, transferNumber: t.transferNumber, fromWarehouseId: t.fromWarehouseId,
          fromWarehouse: fw ? { id: fw.id, name: fw.name, branchId: fw.branchId } : null,
          toWarehouseId: t.toWarehouseId,
          toWarehouse: tw ? { id: tw.id, name: tw.name, branchId: tw.branchId } : null,
          transferDate: t.transferDate,
          items: (t.items || []).map(function (i) { return { id: i.id, productId: i.productId, productName: i.productName, barcode: i.barcode || null, quantity: i.quantity }; })
        };
      }));
    }
    if (method === 'POST' && path === '/api/enterprise/transfers') {
      if (body.fromWarehouseId === body.toWarehouseId) return fail(400, 'لا يمكن التحويل لنفس المخزن');
      var nt = {
        id: crypto.randomUUID(), transferNumber: 'TR-' + nowStamp(),
        fromWarehouseId: body.fromWarehouseId, toWarehouseId: body.toWarehouseId,
        transferDate: new Date().toISOString(),
        items: (body.items || []).map(function (i) {
          var prod = d.products.find(function (p) { return p.id === i.productId; });
          return { id: crypto.randomUUID(), productId: i.productId, productName: prod ? prod.name : '', barcode: prod ? (prod.barcode || null) : null, quantity: Number(i.quantity) || 0 };
        })
      };
      d.transfers.push(nt);
      audit('Transfer', 'Inventory', 'إذن تحويل ' + nt.transferNumber); saveDb();
      return ok(nt);
    }
    return null;
  }

  // ---- INVENTORY ----
  function inventoryHandlers(method, full, body) {
    var d = loadDb();
    var m;
    if (method === 'GET' && full.pathname === '/api/inventory/products') {
      return ok(d.products.slice().sort(function (a, b) { return b.createdAt > a.createdAt ? 1 : -1; }));
    }
    if (method === 'POST' && full.pathname === '/api/inventory/products') {
      if (!body.name) return fail(400, 'اسم الصنف مطلوب');
      var np = {
        id: crypto.randomUUID(), name: body.name.trim(),
        barcode: (body.barcode || '').trim() || null,
        costPrice: Number(body.costPrice) || 0, unitPrice: Number(body.unitPrice) || 0,
        stockQuantity: Number(body.stockQuantity) || 0,
        reorderLevel: body.reorderLevel !== undefined ? Number(body.reorderLevel) : 5,
        createdAt: new Date().toISOString()
      };
      d.products.push(np);
      audit('Create', 'Product', 'إضافة صنف ' + np.name); saveDb();
      return ok(np);
    }
    if (method === 'GET' && (m = full.pathname.match(/^\/api\/inventory\/products\/by-barcode\/(.+)$/))) {
      var code = decodeURIComponent(m[1]);
      var p = d.products.find(function (x) { return x.barcode === code; });
      if (!p) return fail(404, 'لم يتم العثور على صنف بهذا الباركود');
      return ok(p);
    }
    if (method === 'PUT' && (m = full.pathname.match(/^\/api\/inventory\/products\/([0-9a-fA-F-]+)$/))) {
      var pp = d.products.find(function (x) { return x.id === m[1]; });
      if (!pp) return fail(404, 'الصنف غير موجود');
      pp.unitPrice = Number(body.unitPrice) || 0;
      pp.costPrice = Number(body.costPrice) || 0; saveDb();
      return ok(pp);
    }
    return null;
  }

  // ---- SALES (part 1: parties + statement) ----
  function salesHandlers1(method, full, body) {
    var d = loadDb();
    var m;
    if (method === 'GET' && full.pathname === '/api/sales/parties') {
      var type = full.searchParams.get('type');
      var list = d.parties.slice();
      if (type) list = list.filter(function (p) { return p.type === type; });
      return ok(list);
    }
    if (method === 'POST' && full.pathname === '/api/sales/parties') {
      if (!body.name) return fail(400, 'اسم العميل أو المورد مطلوب');
      var open = Number(body.openingBalance) || 0;
      var np = { id: crypto.randomUUID(), name: body.name.trim(), type: body.type || 'Customer', phone: body.phone || null, openingBalance: open, currentBalance: open };
      d.parties.push(np); saveDb();
      return ok(np);
    }
    if (method === 'GET' && (m = full.pathname.match(/^\/api\/sales\/parties\/([0-9a-fA-F-]+)\/statement$/))) {
      var party = d.parties.find(function (x) { return x.id === m[1]; });
      if (!party) return fail(404, 'الطرف غير موجود');
      var movements = [];
      d.invoices.filter(function (i) { return i.partyId === m[1]; }).forEach(function (inv) {
        var isSale = inv.invoiceType === 'Sale';
        movements.push({
          date: inv.invoiceDate, reference: inv.invoiceNumber,
          description: isSale ? 'فاتورة مبيعات' : 'فاتورة مشتريات',
          debit: isSale ? Number(inv.totalAmount || 0) : 0,
          credit: isSale ? 0 : Number(inv.totalAmount || 0)
        });
      });
      d.treasuryTransactions.filter(function (v) { return v.partyId === m[1]; }).forEach(function (v) {
        movements.push({
          date: v.transactionDate, reference: v.voucherNumber,
          description: v.notes || (v.transactionType === 'Receipt' ? 'سند قبض' : 'سند صرف'),
          debit: v.transactionType === 'Payment' ? Number(v.amount || 0) : 0,
          credit: v.transactionType === 'Receipt' ? Number(v.amount || 0) : 0
        });
      });
      movements.sort(function (a, b) { return a.date > b.date ? 1 : -1; });
      return ok({ party: party, movements: movements });
    }
    return null;
  }

  // ---- SALES (part 2: invoices) ----
  function salesHandlers2(method, path, body) {
    var d = loadDb();
    if (method === 'GET' && path === '/api/sales/invoices') {
      var invs = d.invoices.slice();
      invs.sort(function (a, b) { return b.invoiceDate > a.invoiceDate ? 1 : -1; });
      return ok(invs);
    }
    if (method === 'POST' && path === '/api/sales/invoices') {
      var items = (body.items || []);
      if (!items.length) return fail(400, 'الفاتورة لا تحتوي على أصناف');
      var isSale = body.invoiceType === 'Sale';
      var ni = {
        id: crypto.randomUUID(),
        invoiceNumber: (isSale ? 'INV' : 'PUR') + '-' + nowStamp(),
        invoiceType: body.invoiceType,
        partyId: body.partyId || null,
        partyName: '',
        warehouseId: body.warehouseId || null,
        paymentMethod: body.paymentMethod || 'Cash',
        subTotal: 0,
        discountAmount: Number(body.discountAmount) || 0,
        taxRate: Number(body.taxRate) || 0,
        taxAmount: 0,
        totalAmount: 0,
        invoiceDate: new Date().toISOString(),
        items: []
      };
      var sub = 0;
      for (var i = 0; i < items.length; i++) {
        var it = items[i];
        var prod = d.products.find(function (p) { return p.id === it.productId; });
        if (!prod) continue;
        if (isSale && Number(prod.stockQuantity) < Number(it.quantity)) {
          return fail(400, 'الكمية المتاحة من (' + prod.name + ') هي ' + prod.stockQuantity + ' فقط');
        }
        prod.stockQuantity = Number(prod.stockQuantity) + (isSale ? -Number(it.quantity) : Number(it.quantity));
        ni.items.push({
          id: crypto.randomUUID(), invoiceId: ni.id, productId: prod.id,
          productName: prod.name, barcode: prod.barcode || null,
          quantity: Number(it.quantity) || 0, unitPrice: Number(it.unitPrice) || 0
        });
        sub += Number(it.quantity) * Number(it.unitPrice);
      }
      ni.subTotal = sub;
      var afterDiscount = Math.max(0, sub - ni.discountAmount);
      ni.taxAmount = Math.round(afterDiscount * (ni.taxRate / 100) * 100) / 100;
      ni.totalAmount = afterDiscount + ni.taxAmount;
      if (ni.partyId) {
        var pty = d.parties.find(function (x) { return x.id === ni.partyId; });
        if (pty) {
          ni.partyName = pty.name;
          if (ni.paymentMethod === 'Credit') pty.currentBalance = Number(pty.currentBalance || 0) + (isSale ? ni.totalAmount : -ni.totalAmount);
        }
      } else {
        ni.partyName = isSale ? 'عميل نقدي مباشر' : 'مورد نقدي';
      }
      if (ni.paymentMethod === 'Cash' && d.treasuries.length) {
        var tr0 = d.treasuries[0];
        tr0.currentBalance = Number(tr0.currentBalance || 0) + (isSale ? ni.totalAmount : -ni.totalAmount);
      }
      d.invoices.push(ni);
      audit(ni.invoiceType, 'Invoice', 'فاتورة ' + ni.invoiceNumber + ' بقيمة ' + ni.totalAmount); saveDb();
      return ok(ni);
    }
    return null;
  }

  // ---- NOTIFICATIONS ----
  function notificationHandlers(method, body) {
    var d = loadDb();
    if (method === 'GET') {
      return ok(d.notifications.slice().sort(function (a, b) { return b.id - a.id; }).slice(0, 50));
    }
    if (method === 'POST') {
      var n = {
        id: d.notifications.length ? Math.max.apply(null, d.notifications.map(function (x) { return x.id; })) + 1 : 1,
        title: body.title || '', message: body.message || '', type: body.type || 'info',
        actor: body.actor || 'النظام', isRead: false, createdAt: new Date().toISOString()
      };
      d.notifications.push(n); saveDb();
      return ok(n);
    }
    if (method === 'DELETE') {
      d.notifications = []; saveDb();
      return ok({ message: 'تم مسح الإشعارات' });
    }
    return null;
  }

  // ---- AI ----
  function aiHandlers(body) {
    var d = loadDb();
    var msg = (body.message || '').trim();
    if (!msg) return ok({ reply: 'اكتب سؤالك أو الأمر وسأنفذه فوراً.' });
    var addCust = msg.match(/اضف\s+عميل\s+(.+?)\s+(01\d{9})(?:\s+رصيد\s+(\d+(?:\.\d+)?))?/);
    if (addCust) {
      var name = addCust[1].trim(); var phone = addCust[2].trim();
      var bal = addCust[3] ? parseFloat(addCust[3]) : 0;
      d.parties.push({ id: crypto.randomUUID(), name: name, type: 'Customer', phone: phone, openingBalance: bal, currentBalance: bal }); saveDb();
      return ok({ reply: '✅ تم إضافة العميل (' + name + ') برقم ' + phone + ' ورصيد افتتاحي ' + money(bal) + '.' });
    }
    var addProd = msg.match(/اضف\s+صنف\s+(.+?)\s+سعر\s+(\d+(?:\.\d+)?)(?:\s+كمية\s+(\d+(?:\.\d+)?))?/);
    if (addProd) {
      var pn = addProd[1].trim(); var price = parseFloat(addProd[2]);
      var qty = addProd[3] ? parseFloat(addProd[3]) : 0;
      d.products.push({ id: crypto.randomUUID(), name: pn, barcode: null, costPrice: Math.round(price * 0.8 * 100) / 100, unitPrice: price, stockQuantity: qty, reorderLevel: 5, createdAt: new Date().toISOString() }); saveDb();
      return ok({ reply: '✅ تم إضافة الصنف (' + pn + ') بسعر بيع ' + money(price) + ' وكمية ' + qty + '.' });
    }
    if (msg.indexOf('خزينة') >= 0 || msg.indexOf('الخزينة') >= 0 || msg.indexOf('ملخص') >= 0) {
      var sales = d.invoices.filter(function (i) { return i.invoiceType === 'Sale'; }).reduce(function (s, i) { return s + Number(i.totalAmount || 0); }, 0);
      var purchases = d.invoices.filter(function (i) { return i.invoiceType === 'Purchase'; }).reduce(function (s, i) { return s + Number(i.totalAmount || 0); }, 0);
      var cash = d.treasuries.reduce(function (s, t) { return s + Number(t.currentBalance || 0); }, 0);
      var itemsCount = d.products.length;
      return ok({ reply: '📊 ملخص الوضع الحالي:\n• رصيد الخزائن: ' + money(cash) + '\n• إجمالي المبيعات: ' + money(sales) + '\n• إجمالي المشتريات: ' + money(purchases) + '\n• عدد الأصناف المسجلة: ' + itemsCount });
    }
    var custQuery = msg.match(/(?:حساب|رصيد)\s+عميل\s+(.+)/);
    if (custQuery) {
      var qName = custQuery[1].trim();
      var p2 = d.parties.find(function (x) { return x.name.indexOf(qName) >= 0; });
      if (!p2) return ok({ reply: 'لم أجد عميلاً باسم (' + qName + ').' });
      return ok({ reply: '👤 العميل: ' + p2.name + '\n• الهاتف: ' + (p2.phone || '-') + '\n• الرصيد الحالي: ' + money(p2.currentBalance || 0) });
    }
    return ok({ reply: 'يمكنني مساعدتك في:\n1. ملخص المبيعات والخزينة\n2. حساب عميل <الاسم>\n3. اضف عميل <الاسم> <رقم الهاتف> رصيد <المبلغ>\n4. اضف صنف <الاسم> سعر <السعر> كمية <الكمية>' });
  }

  // ---- ROUTER ----
  function demoApi(method, url, body) {
    var full;
    try { full = new URL(url, window.location.href); } catch (e) { return null; }
    var p = full.pathname;
    var r;
    if (p.indexOf('/api/auth') === 0) r = authHandlers(method, p, body);
    else if (p.indexOf('/api/enterprise') === 0) r = enterpriseHandlers1(method, p, body) || enterpriseHandlers2(method, p, body);
    else if (p.indexOf('/api/inventory') === 0) r = inventoryHandlers(method, full, body);
    else if (p.indexOf('/api/sales') === 0) r = salesHandlers1(method, full, body) || salesHandlers2(method, p, body);
    else if (p.indexOf('/api/notifications') === 0) r = notificationHandlers(method, body);
    else if (p === '/api/ai/ask') r = aiHandlers(body);
    if (r) { window.__TAKWEEN_DEMO__ = true; return r; }
    return null;
  }

  // ---- FETCH WRAPPER ----
  var isGithubPages = /(^|\.)github\.io$/i.test(window.location.hostname);
  var forceDemo = window.location.hash.indexOf('#demo') >= 0;
  var realFetch = window.fetch;
  window.fetch = function (input, init) {
    var method = (init && init.method) ? String(init.method).toUpperCase() : 'GET';
    var urlStr = (typeof input === 'string') ? input : (input && input.url) ? input.url : String(input);
    var url;
    try { url = new URL(urlStr, window.location.href); } catch (e) { return realFetch.apply(window, [input, init]); }
    var isApiPath = url.pathname.indexOf('/api/') === 0;
    if (isApiPath && url.origin === window.location.origin && (isGithubPages || forceDemo)) {
      var parsedBody = null;
      if (init && init.body && typeof init.body === 'string') {
        try { parsedBody = JSON.parse(init.body); } catch (e) { parsedBody = {}; }
      } else {
        parsedBody = (init && init.body && typeof init.body === 'object') ? init.body : {};
      }
      var resp = demoApi(method, urlStr, parsedBody);
      if (resp) {
        if (resp && typeof resp.then === 'function') {
          return resp.then(function (r2) { return r2 ? r2 : realFetch.apply(window, [input, init]); });
        }
        return Promise.resolve(resp);
      }
    }
    return realFetch.apply(window, [input, init]);
  };

  // ---- BOOT: seed on first run ----
  if (isGithubPages || forceDemo) {
    var d0 = loadDb();
    if (!d0.users || !d0.users.length) {
      seed(d0).then(function () { saveDb(); });
    }
    window.__TAKWEEN_DEMO__ = true;
    if (window.console) console.info('[TakweenOS] Demo mode active — data is stored locally in this browser.');
  }
})();
