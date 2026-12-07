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