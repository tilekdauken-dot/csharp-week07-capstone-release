(function ($) {
    "use strict";

    $.validator.addMethod("avatarfile", function (_, element) {
        const file = element.files[0];
        if (!file) return true;
        const match = /^([^.\\/]+)\.(png|jpe?g)$/i.exec(file.name);
        if (!match) return false;
        const format = match[2].toLowerCase() === "png" ? "image/png" : "image/jpeg";
        return file.type.toLowerCase() === format;
    });
    $.validator.unobtrusive.adapters.addBool("avatarfile");

    $.validator.addMethod("avatarsize", function (_, element, maximum) {
        const file = element.files[0];
        return !file || (file.size > 0 && file.size <= Number(maximum));
    });
    $.validator.unobtrusive.adapters.addSingleVal("avatarsize", "max");
})(jQuery);
