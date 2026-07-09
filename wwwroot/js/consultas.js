// consultas.js — lógica del módulo Consultas y Reportes

function cambiarTab(nombre, btn) {
  document.querySelectorAll('.tab-content').forEach(function(t) { t.style.display = 'none'; });
  document.querySelectorAll('.tab-btn').forEach(function(b) { b.classList.remove('active'); });
  document.getElementById('tab-' + nombre).style.display = 'block';
  btn.classList.add('active');
  var inp = document.getElementById('tabInput');
  if (inp) inp.value = nombre;
}

function filtrar(tablaId, texto) {
  var filas = document.querySelectorAll('#' + tablaId + ' tbody tr');
  filas.forEach(function(f) {
    f.style.display = f.textContent.toLowerCase().indexOf(texto.toLowerCase()) >= 0 ? '' : 'none';
  });
}

function imprimirReporte(titulo, tablaId, desde, hasta) {
  var tabla = document.getElementById(tablaId);
  if (!tabla) return;

  var filas = tabla.querySelectorAll('tbody tr');
  var visibles = [];
  filas.forEach(function(f) {
    if (f.style.display !== 'none') visibles.push(f);
  });

  var encabezados = [];
  tabla.querySelectorAll('thead th').forEach(function(th) { encabezados.push(th.innerText); });

  var pie = tabla.querySelector('tfoot tr');

  var periodoHtml = '';
  if (desde || hasta) {
    periodoHtml = '<p style="margin:2px 0;font-size:12px;color:#555;">Período: ' + (desde || 'inicio') + ' al ' + (hasta || 'hoy') + '</p>';
  }

  var filasPie = '';
  if (pie) {
    var celdas = pie.querySelectorAll('td');
    var html = '<tr style="background:#ede9f6;font-weight:bold;">';
    celdas.forEach(function(td) {
      html += '<td colspan="' + td.colSpan + '" style="padding:7px 10px;text-align:' + (td.style.textAlign || 'left') + '">' + td.innerText + '</td>';
    });
    html += '</tr>';
    filasPie = html;
  }

  var theadHtml = '<tr>';
  encabezados.forEach(function(e) { theadHtml += '<th>' + e + '</th>'; });
  theadHtml += '</tr>';

  var tbodyHtml = '';
  visibles.forEach(function(tr) {
    tbodyHtml += '<tr>';
    tr.querySelectorAll('td').forEach(function(td) { tbodyHtml += '<td>' + td.innerText.trim() + '</td>'; });
    tbodyHtml += '</tr>';
  });

  var now = new Date();
  var fechaGen = now.toLocaleDateString('es-HN', { day: '2-digit', month: '2-digit', year: 'numeric' })
               + ' ' + now.toLocaleTimeString('es-HN', { hour: '2-digit', minute: '2-digit' });

  var html = '<!DOCTYPE html><html><head><meta charset="utf-8"/><title>' + titulo + '</title>';
  html += '<style>';
  html += '* { box-sizing: border-box; margin: 0; padding: 0; }';
  html += 'body { font-family: Segoe UI, Arial, sans-serif; font-size: 12px; color: #222; background: #fff; padding: 24px; }';
  html += '.rpt-header { border-bottom: 2px solid #6c3eef; padding-bottom: 10px; margin-bottom: 14px; display: flex; justify-content: space-between; align-items: flex-end; }';
  html += '.rpt-titulo { font-size: 16px; font-weight: 700; color: #6c3eef; }';
  html += '.rpt-empresa { font-size: 11px; color: #555; text-align: right; }';
  html += 'table { width: 100%; border-collapse: collapse; margin-top: 10px; }';
  html += 'th { background: #6c3eef; color: #fff; padding: 7px 10px; text-align: left; font-size: 11px; }';
  html += 'td { padding: 6px 10px; border-bottom: 1px solid #e8e8e8; font-size: 11px; }';
  html += 'tr:nth-child(even) td { background: #f8f6ff; }';
  html += '.rpt-pie { margin-top: 20px; font-size: 11px; color: #888; text-align: right; }';
  html += '.no-print { margin-top: 16px; display: flex; gap: 10px; }';
  html += '.btn-imp { padding: 8px 20px; background: #6c3eef; color: #fff; border: none; border-radius: 6px; cursor: pointer; font-size: 13px; }';
  html += '.btn-cerr { padding: 8px 20px; background: #eee; color: #333; border: none; border-radius: 6px; cursor: pointer; font-size: 13px; }';
  html += '@media print { .no-print { display: none; } }';
  html += '</style></head><body>';
  html += '<div class="rpt-header">';
  html += '<div><div class="rpt-titulo">' + titulo + '</div>' + periodoHtml;
  html += '<p style="font-size:11px;color:#888;margin-top:4px;">Generado: ' + fechaGen + '</p></div>';
  html += '<div class="rpt-empresa"><strong>SIIF &mdash; Sistema de Información de Inventario y Facturación</strong><br/><span>Reporte generado automáticamente</span></div>';
  html += '</div>';
  html += '<table><thead>' + theadHtml + '</thead><tbody>' + tbodyHtml + '</tbody>';
  if (filasPie) html += '<tfoot>' + filasPie + '</tfoot>';
  html += '</table>';
  html += '<div class="rpt-pie">Total de registros: ' + visibles.length + '</div>';
  html += '<div class="no-print">';
  html += '<button class="btn-imp" onclick="window.print()">Imprimir</button>';
  html += '<button class="btn-cerr" onclick="window.close()">Cerrar</button>';
  html += '</div></body></html>';

  var win = window.open('', '_blank', 'width=900,height=700');
  if (!win) { alert('El navegador bloqueó la ventana emergente. Por favor permítela para este sitio.'); return; }
  win.document.write(html);
  win.document.close();
  win.focus();
}
