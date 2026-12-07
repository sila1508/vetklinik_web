// jQuery Validation Türkçe Sayı ve Ondalık Biçimi (tr-TR)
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
})(window.jQuery);
