// caja.js — funciones del modulo Caja

// Fuerza punto decimal en campos de monto (type=text), sin importar
// el idioma del navegador (los <input type=number> usan coma segun
// el idioma del navegador y no dejan escribir punto en ese caso).
function soloDecimal(el) {
  var v = el.value.replace(',', '.').replace(/[^0-9.]/g, '');
  var partes = v.split('.');
  if (partes.length > 2) v = partes[0] + '.' + partes.slice(1).join('');
  el.value = v;
}

function calcularDiferencia(contado) {
  var el2 = document.getElementById('caja-data');
  var saldo = el2 ? parseFloat(el2.getAttribute('data-saldo') || '0') : 0;
  var c = parseFloat(contado) || 0;
  var dif = c - saldo;
  var el = document.getElementById('preview-dif');
  var vl = document.getElementById('dif-valor');
  el.style.display = 'block';
  if (dif < 0) {
    el.style.background = '#fdecea';
    vl.style.color = '#e74c3c';
    vl.innerText = 'Faltante L ' + Math.abs(dif).toFixed(2);
  } else if (dif > 0) {
    el.style.background = '#fef9e7';
    vl.style.color = '#f39c12';
    vl.innerText = 'Sobrante L ' + dif.toFixed(2);
  } else {
    el.style.background = '#eafaf1';
    vl.style.color = '#27ae60';
    vl.innerText = 'Cuadre exacto';
  }
}

function confirmarCierre() {
  return confirm('Confirmas el cierre de caja? Esta accion no se puede deshacer.');
}

function filtrarMov(texto) {
  filtrar('tablaMov', texto);
}

function imprimirReporteCaja(desde, hasta, cajero, esAdmin) {
  var tabla = document.getElementById('tablaHistorialCaja');
  if (!tabla) { alert('No hay historial para imprimir.'); return; }

  var periodo = (desde && hasta && desde === hasta)
    ? 'Fecha: ' + formatearFecha(desde)
    : 'Del ' + formatearFecha(desde) + ' al ' + formatearFecha(hasta);

  var titulo = esAdmin === 'true'
    ? 'Reporte de Caja — Todos los cajeros'
    : 'Reporte de Caja — ' + cajero;

  var css = 'body{font-family:Segoe UI,sans-serif;padding:20px;font-size:12px;color:#222;}';
  css += 'h2{color:#6c3eef;margin:0 0 4px;}';
  css += '.sub{color:#666;font-size:12px;margin-bottom:14px;}';
  css += 'table{width:100%;border-collapse:collapse;font-size:11px;}';
  css += 'th{background:#6c3eef;color:#fff;padding:6px 8px;text-align:left;}';
  css += 'td{padding:5px 8px;border-bottom:1px solid #e5e7eb;}';
  css += 'tr:nth-child(even) td{background:#f9f9ff;}';
  css += 'tfoot td{background:#ede9fe!important;font-weight:700;color:#4c1d95;border-top:2px solid #6c3eef;}';
  css += '.no-print{margin-top:16px;display:flex;gap:8px;}';
  css += 'button{padding:7px 14px;cursor:pointer;border:none;border-radius:6px;font-size:12px;}';
  css += '.verde{color:#27ae60;font-weight:600;} .rojo{color:#e74c3c;font-weight:600;}';
  css += '.naranja{color:#f39c12;font-weight:600;}';
  css += '@media print{.no-print{display:none!important;} body{padding:8px;}}';

  var win = window.open('', '_blank', 'width=900,height=650');
  var html = '<!DOCTYPE html><html><head><meta charset="utf-8">'
    + '<title>' + titulo + '<\/title>'
    + '<style>' + css + '<\/style><\/head><body>'
    + '<h2>' + titulo + '<\/h2>'
    + '<p class="sub">' + periodo + '<\/p>'
    + tabla.outerHTML
    + '<div class="no-print">'
    + '<button onclick="window.print()" style="background:#6c3eef;color:#fff">Imprimir<\/button>'
    + '<button onclick="window.close()" style="background:#eee">Cerrar<\/button>'
    + '<\/div>'
    + '<\/body><\/html>';

  win.document.write(html);
  win.document.close();
  win.focus();
}

function formatearFecha(iso) {
  if (!iso) return '';
  var p = iso.split('-');
  return p.length === 3 ? p[2] + '/' + p[1] + '/' + p[0] : iso;
}

function imprimirCierre() {
  var el = document.getElementById('resumen-cierre');
  if (!el) return;
  var win = window.open('', '_blank', 'width=500,height=500');
  var estilos = 'body{font-family:Segoe UI,sans-serif;padding:24px;font-size:13px;}';
  estilos += 'h2{color:#6c3eef;border-bottom:2px solid #6c3eef;padding-bottom:6px;}';
  estilos += 'table{width:100%;border-collapse:collapse;}td{padding:6px 4px;}';
  estilos += '.no-print{margin-top:16px;}button{padding:8px 16px;cursor:pointer;border:none;border-radius:6px;}';
  estilos += '@media print{.no-print{display:none;}}';
  var html = '<!DOCTYPE html>'
    + '<html><head><meta charset="utf-8"><title>Cierre de Caja</title>'
    + '<style>' + estilos + '<\/style><\/head>'
    + '<body>'
    + '<h2>Resumen de Cierre de Caja<\/h2>'
    + el.innerHTML
    + '<div class="no-print">'
    + '<button onclick="window.print()" style="background:#6c3eef;color:#fff">Imprimir<\/button> '
    + '<button onclick="window.close()" style="background:#eee">Cerrar<\/button>'
    + '<\/div>'
    + '<\/body><\/html>';
  win.document.write(html);
  win.document.close();
  win.focus();
}
