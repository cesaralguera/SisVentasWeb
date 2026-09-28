/* ═══════════════════ Punto de Venta (Ventas/Index) ═══════════════════ */
var carrito         = {};  // { idarticulo: { nombre, precio, cantidad, stock, porpeso } }
var _tipoPago        = 'EFECTIVO';
var _isv             = (window.ISV_PORCENTAJE || 0) / 100;
var _ultimoAgregado  = null;   // id del último artículo agregado, para resaltar su fila en el carrito
var _confirmCallback = null;   // callback pendiente del modal de confirmación genérico
var _pesoId          = null;   // id del artículo que está pendiente de confirmar en el modal de libras

// Fuerza punto decimal en campos numéricos (type=text), sin importar
// el idioma del navegador (los <input type=number> renderizan el
// teclado/parseo numérico según el idioma del navegador -- si está en
// español, solo dejan escribir coma o bloquean el punto directamente).
function soloDecimal(el) {
  var v = el.value.replace(',', '.').replace(/[^0-9.]/g, '');
  var partes = v.split('.');
  if (partes.length > 2) v = partes[0] + '.' + partes.slice(1).join('');
  el.value = v;
}

// ── Catálogo ──────────────────────────────────────────
function filtrarCatalogo(texto) {
  texto = texto.toLowerCase().trim();
  var cards = document.querySelectorAll('.art-card');
  var visible = 0;
  cards.forEach(function(c) {
    var ok = !texto || c.dataset.nombre.includes(texto) || (c.dataset.codbarra && c.dataset.codbarra.includes(texto));
    c.style.display = ok ? '' : 'none';
    if (ok) visible++;
  });
  document.getElementById('sinResultados').style.display = visible === 0 ? '' : 'none';
}

function agregarAlCarrito(id, btn) {
  var d = btn.dataset;
  var stock = parseFloat(d.stock);
  if (!carrito[id]) {
    carrito[id] = { nombre: d.nombreReal, precio: parseFloat(d.precio), cantidad: 0, stock: stock, porpeso: false };
  }
  if (carrito[id].cantidad >= stock) {
    mostrarToast('No hay más stock disponible de "' + d.nombreReal + '"', 'danger');
    return;
  }
  carrito[id].cantidad++;
  _ultimoAgregado = id;

  // Micro-pulso visual en la tarjeta clickeada
  btn.classList.add('art-card-pulso');
  setTimeout(function() { btn.classList.remove('art-card-pulso'); }, 500);

  renderCarrito();
}

// ── Artículos vendidos por peso (libras) ──────────────
function abrirModalPeso(id) {
  var card = document.querySelector('.art-card[data-id="' + id + '"]');
  if (!card) return;
  var d = card.dataset;
  var stock = parseFloat(d.stock);

  _pesoId = id;
  document.getElementById('pesoModalArticulo').textContent = d.nombreReal;
  document.getElementById('pesoModalStock').textContent = 'Stock disponible: ' + stock.toFixed(3).replace(/\.?0+$/, '') + ' lb';

  var input = document.getElementById('fCantidadPeso');
  input.value = (carrito[id] && carrito[id].cantidad > 0) ? carrito[id].cantidad : '';

  document.getElementById('modalCantidadPeso').classList.add('show');
  setTimeout(function() { input.focus(); }, 50);
}

function cerrarModalPeso() {
  document.getElementById('modalCantidadPeso').classList.remove('show');
  _pesoId = null;
}

function confirmarCantidadPeso() {
  if (_pesoId === null) return;
  var id = _pesoId;
  var card = document.querySelector('.art-card[data-id="' + id + '"]');
  if (!card) { cerrarModalPeso(); return; }
  var d = card.dataset;
  var stock = parseFloat(d.stock);
  var cantidad = parseFloat(document.getElementById('fCantidadPeso').value);

  if (!cantidad || cantidad <= 0) {
    mostrarToast('Ingresa una cantidad válida en libras.', 'warning');
    return;
  }
  if (cantidad > stock) {
    mostrarToast('Stock máximo disponible: ' + stock.toFixed(3).replace(/\.?0+$/, '') + ' lb', 'warning');
    return;
  }

  if (!carrito[id]) {
    carrito[id] = { nombre: d.nombreReal, precio: parseFloat(d.precio), cantidad: 0, stock: stock, porpeso: true };
  }
  carrito[id].cantidad = cantidad;
  _ultimoAgregado = id;

  card.classList.add('art-card-pulso');
  setTimeout(function() { card.classList.remove('art-card-pulso'); }, 500);

  cerrarModalPeso();
  renderCarrito();
}

function quitarDelCarrito(id) {
  delete carrito[id];
  renderCarrito();
}

// ── Carrito ───────────────────────────────────────────
function renderCarrito() {
  var vacio = document.getElementById('carritoVacio');
  var items = document.getElementById('carritoItems');
  var ids   = Object.keys(carrito).filter(function(k) { return carrito[k].cantidad > 0; });

  if (ids.length === 0) {
    vacio.style.display = '';
    items.innerHTML = '';
    recalcularTotales();
    return;
  }

  vacio.style.display = 'none';
  var html = '';
  ids.forEach(function(id) {
    var item = carrito[id];
    var esNuevo = _ultimoAgregado !== null && String(id) === String(_ultimoAgregado);
    var controles = item.porpeso
      ? '<span class="cart-item-peso">' + item.cantidad.toFixed(3).replace(/\.?0+$/, '') + ' lb</span>' +
        '<button onclick="abrirModalPeso(' + id + ')" class="qty-btn" title="Editar cantidad"><i class="bi bi-pencil" style="font-size:14px"></i></button>' +
        '<button onclick="quitarDelCarrito(' + id + ')" class="qty-btn" title="Quitar"><i class="bi bi-trash" style="font-size:14px"></i></button>'
      : '<button onclick="cambiarCantidad(' + id + ',-1)" class="qty-btn">−</button>' +
        '<span class="cart-item-cantidad">' + item.cantidad + '</span>' +
        '<button onclick="cambiarCantidad(' + id + ',1)"  class="qty-btn">+</button>';
    html += '<div class="cart-item' + (esNuevo ? ' cart-item-nuevo' : '') + '" data-id="' + id + '">' +
      '<div style="flex:1;min-width:0">' +
        '<div class="cart-item-nombre">' + item.nombre + '</div>' +
        '<div class="cart-item-precio">L. ' + item.precio.toFixed(2) + (item.porpeso ? ' / lb' : ' c/u') + '</div>' +
      '</div>' +
      '<div style="display:flex;align-items:center;gap:8px;flex-shrink:0">' +
        controles +
      '</div>' +
      '<div class="cart-item-subtotal">' +
        'L. ' + (item.precio * item.cantidad).toFixed(2) +
      '</div>' +
    '</div>';
  });
  items.innerHTML = html;
  _ultimoAgregado = null; // el resaltado solo debe aplicar una vez, en este render
  recalcularTotales();
}

function cambiarCantidad(id, delta) {
  if (!carrito[id]) return;
  var nueva = carrito[id].cantidad + delta;
  if (nueva > carrito[id].stock) { mostrarToast('Stock máximo disponible: ' + carrito[id].stock, 'warning'); return; }
  if (nueva <= 0) delete carrito[id];
  else carrito[id].cantidad = nueva;
  renderCarrito();
}

function limpiarCarrito() {
  if (Object.keys(carrito).length === 0) return;
  mostrarConfirmacion('¿Desea limpiar el carrito?', function() {
    carrito = {};
    document.getElementById('carritoItems').innerHTML = '';
    document.getElementById('carritoVacio').style.display = '';
    document.getElementById('fDescuento').value    = '0';
    document.getElementById('fMontoPagado').value  = '0';
    recalcularTotales();
  }, 'Limpiar carrito');
}

function recalcularTotales() {
  var ids      = Object.keys(carrito).filter(function(k) { return carrito[k].cantidad > 0; });
  var subtotal = ids.reduce(function(s, id) { return s + carrito[id].precio * carrito[id].cantidad; }, 0);
  var descPct  = parseFloat(document.getElementById('fDescuento').value) || 0;
  var descMonto= subtotal * descPct / 100;
  var neto     = subtotal - descMonto;
  var isv      = neto * _isv;
  var total    = neto + isv;

  document.getElementById('lblSubtotal').textContent     = 'L. ' + subtotal.toFixed(2);
  document.getElementById('lblDescuentoMonto').textContent = '- L. ' + descMonto.toFixed(2);
  document.getElementById('lblIsv').textContent          = 'L. ' + isv.toFixed(2);
  document.getElementById('lblTotal').textContent        = 'L. ' + total.toFixed(2);
  calcularCambio();
}

function calcularCambio() {
  if (_tipoPago !== 'EFECTIVO') { document.getElementById('lblCambio').textContent = ''; return; }
  var totalStr = document.getElementById('lblTotal').textContent.replace('L. ','').replace(',','');
  var total    = parseFloat(totalStr) || 0;
  var recibido = parseFloat(document.getElementById('fMontoPagado').value) || 0;
  var cambio   = recibido - total;
  var lbl      = document.getElementById('lblCambio');
  if (recibido > 0) {
    lbl.textContent = cambio >= 0 ? 'Cambio: L. ' + cambio.toFixed(2) : '⚠ Falta: L. ' + Math.abs(cambio).toFixed(2);
    lbl.style.color = cambio >= 0 ? '#059669' : '#DC2626';
  } else {
    lbl.textContent = '';
  }
}

function setTipoPago(tipo, btnId) {
  _tipoPago = tipo;
  document.querySelectorAll('.btn-pago').forEach(function(b) { b.classList.remove('activo'); });
  document.getElementById(btnId).classList.add('activo');
  document.getElementById('panelEfectivo').style.display = tipo === 'EFECTIVO' ? '' : 'none';
  document.getElementById('hTipoPago').value = tipo;
}

function actualizarCliente(val) {
  document.getElementById('hIdcliente').value = val;
}

// ── Cobrar ────────────────────────────────────────────
function cobrar() {
  var ids = Object.keys(carrito).filter(function(k) { return carrito[k].cantidad > 0; });
  if (ids.length === 0) { mostrarToast('El carrito está vacío.', 'warning'); return; }

  var items = ids.map(function(id) {
    return { Idarticulo: parseInt(id), Nombre: carrito[id].nombre,
             Cantidad: carrito[id].cantidad, Precio: carrito[id].precio };
  });

  var descPct  = parseFloat(document.getElementById('fDescuento').value) || 0;
  var subtotal = ids.reduce(function(s, id) { return s + carrito[id].precio * carrito[id].cantidad; }, 0);
  var descMonto= subtotal * descPct / 100;
  var neto     = subtotal - descMonto;
  var isv      = neto * _isv;
  var total    = neto + isv;

  if (_tipoPago === 'EFECTIVO') {
    var recibido = parseFloat(document.getElementById('fMontoPagado').value) || 0;
    if (recibido < total) {
      mostrarToast('El monto recibido (L. ' + recibido.toFixed(2) + ') es menor al total (L. ' + total.toFixed(2) + ').', 'warning');
      return;
    }
  }

  mostrarConfirmacion('¿Confirmar venta por L. ' + total.toFixed(2) + '?', function() {
    document.getElementById('carritoJson').value    = JSON.stringify(items);
    document.getElementById('hDescuento').value     = descMonto.toFixed(2);
    document.getElementById('hMontoPagado').value   = (_tipoPago === 'EFECTIVO')
      ? document.getElementById('fMontoPagado').value
      : total.toFixed(2);
    document.getElementById('hObservaciones').value = document.getElementById('fObservaciones').value;

    var btn = document.getElementById('btnCobrar');
    btn.disabled = true;
    btn.innerHTML = '<i class="bi bi-hourglass-split"></i> Procesando...';

    document.getElementById('formVenta').submit();
  }, 'Confirmar venta');
}

// ── Toasts ────────────────────────────────────────────
function mostrarToast(mensaje, tipo) {
  var cont = document.getElementById('toastContainer');
  if (!cont) { return; }
  var icono = tipo === 'success' ? 'bi-check-circle-fill' : (tipo === 'warning' ? 'bi-exclamation-triangle-fill' : 'bi-x-circle-fill');
  var el = document.createElement('div');
  el.className = 'toast toast-' + (tipo || 'danger');
  el.innerHTML = '<i class="bi ' + icono + '"></i><span>' + mensaje + '</span>';
  cont.appendChild(el);
  setTimeout(function() {
    el.classList.add('saliendo');
    setTimeout(function() { el.remove(); }, 220);
  }, 3200);
}

// ── Modal de confirmación genérico ───────────────────
function mostrarConfirmacion(mensaje, onAceptar, tituloOpcional) {
  document.getElementById('confirmModalTitulo').textContent = tituloOpcional || 'Confirmar';
  document.getElementById('confirmModalMensaje').textContent = mensaje;
  _confirmCallback = onAceptar;
  document.getElementById('modalConfirmacion').classList.add('show');
}

function confirmModalAceptar() {
  document.getElementById('modalConfirmacion').classList.remove('show');
  var cb = _confirmCallback;
  _confirmCallback = null;
  if (cb) cb();
}

function confirmModalCancelar() {
  document.getElementById('modalConfirmacion').classList.remove('show');
  _confirmCallback = null;
}
