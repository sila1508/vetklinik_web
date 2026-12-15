// jQuery Validation Türkçe Sayı ve Özel Kurallar (tr-TR)
// Nokta binlik, virgül ondalık: 120,50 · 1.250,50
(function ($) {
    if (!$ || !$.validator) return;

    var TR = /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/;

    function sayiya(metin) {
        return parseFloat(metin.replace(/\./g, '').replace(',', '.'));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || TR.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        if (this.optional(element)) return true;
        var n = TR.test(value) ? sayiya(value) : NaN;
        return n >= Number(param[0]) && n <= Number(param[1]);
    };

    $.validator.addMethod('buyukharf', function (value, element) {
        if (this.optional(element) || !value) return true;
        var ilk = value.charAt(0);
        return ilk === ilk.toLocaleUpperCase('tr-TR') && ilk !== ilk.toLocaleLowerCase('tr-TR');
    });

    $.validator.unobtrusive.adapters.addBool('buyukharf');

    $.validator.addMethod('gelecektarih', function (value, element) {
        if (this.optional(element) || !value) return true;
        var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
        var girilen = m
            ? new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]))
            : new Date(value);
        if (isNaN(girilen.getTime())) return false;
        var bugun = new Date();
        bugun.setHours(0, 0, 0, 0);
        return girilen >= bugun;
    });

    $.validator.unobtrusive.adapters.addBool('gelecektarih');
})(window.jQuery);
