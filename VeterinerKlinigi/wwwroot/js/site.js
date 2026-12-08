// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


// @ts-nocheck
$(document).on('click', '#btnUygunSaat', function () {
    var hizmetId = $('#hizmetSelect').val();
    var tarihVal = $('#tarihInput').val();
    if (!hizmetId || !tarihVal) {
        alert('Lütfen önce hizmet ve tarih seçin.');
        return;
    }
    var tarih = tarihVal.split('T')[0];
    $.getJSON('/Randevu/UygunSaatlerJson', { hizmetId: hizmetId, tarih: tarih }, function (data) {
        if (!data || data.length === 0) {
            $('#uygunSaatListesi').html('<div class="alert alert-warning mb-0">Seçilen gün için uygun saat bulunamadı.</div>');
            return;
        }
        var html = '<div class="d-flex flex-wrap gap-2">';
        data.forEach(function (s) {
            var dt = s.baslangic.substring(0, 16);
            html += '<button type="button" class="btn btn-sm btn-outline-success slot-btn" data-vet="' + s.veterinerId + '" data-dt="' + dt + '">'
                + s.veterinerAd + ' (' + s.saatAraligi + ')</button>';
        });
        html += '</div>';
        $('#uygunSaatListesi').html(html);
    });
});

$(document).on('click', '.slot-btn', function () {
    $('#veterinerSelect').val($(this).data('vet'));
    $('#tarihInput').val($(this).data('dt'));
});

function raporlariYukle() {
    if ($('#ciroTabloBody').length === 0) return;

    $.getJSON('/api/klinik/ciro-raporu', function (data) {
        if (!data || data.length === 0) {
            $('#ciroTabloBody').html('<tr><td colspan="3" class="text-muted">Henüz onaylanmış veya tamamlanmış randevu yok.</td></tr>');
            return;
        }
        var html = '';
        var genelToplam = 0;
        data.forEach(function (item) {
            genelToplam += item.toplamCiro;
            html += '<tr><td>' + item.hizmetAdi + '</td><td>' + item.randevuSayisi + '</td><td>' + item.toplamCiro.toFixed(2) + ' ₺</td></tr>';
        });
        html += '<tr class="table-info fw-bold"><td colspan="2">GENEL TOPLAM</td><td>' + genelToplam.toFixed(2) + ' ₺</td></tr>';
        $('#ciroTabloBody').html(html);
    });

    $.getJSON('/api/klinik/veterinerler', function (data) {
        if (!data || data.length === 0) {
            $('#vetApiTabloBody').html('<tr><td colspan="3" class="text-muted">Kayıtlı veteriner yok.</td></tr>');
            return;
        }
        var html = '';
        data.forEach(function (v) {
            html += '<tr><td>' + v.adSoyad + '</td><td>' + v.uzmanlikAlani + '</td><td>' + v.hizmetler.join(', ') + '</td></tr>';
        });
        $('#vetApiTabloBody').html(html);
    });
}

$(function () {
    raporlariYukle();
});

$(document).on('click', '#btnRaporYenile', function () {
    raporlariYukle();
});