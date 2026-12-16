(function () {
    "use strict";

    function toEnglishDigits(value) {
        return value
            .replace(/[۰-۹]/g, function (d) {
                return String("۰۱۲۳۴۵۶۷۸۹".indexOf(d));
            })
            .replace(/[٠-٩]/g, function (d) {
                return String("٠١٢٣٤٥٦٧٨٩".indexOf(d));
            });
    }

    function validateDate(input) {
        var raw = input.value.trim();

        input.setCustomValidity("");

        if (!raw) {
            return true;
        }

        var normalized = toEnglishDigits(raw);
        var match = normalized.match(/^(\d{4})\/(\d{1,2})\/(\d{1,2})$/);

        if (!match) {
            input.setCustomValidity("تاریخ را به شکل سال/ماه/روز وارد کنید؛ مانند 1405/09/09.");
            return false;
        }

        var year = Number(match[1]);
        var month = Number(match[2]);
        var day = Number(match[3]);

        var picker = input._azarDatepicker;

        if (!picker) {
            input.setCustomValidity("تقویم شمسی برای این فیلد راه‌اندازی نشده است.");
            return false;
        }

        picker.setValueFromString(
            year + "/" +
            String(month).padStart(2, "0") + "/" +
            String(day).padStart(2, "0")
        );

        var result = picker.getValue();

        if (!result ||
            result.year !== year ||
            result.month !== month ||
            result.day !== day) {
            input.setCustomValidity("تاریخ شمسی واردشده معتبر نیست.");
            return false;
        }

        input.value = result.formatted;
        input.setCustomValidity("");
        return true;
    }

    function initializePersianDatepickers() {
        if (!window.AzarDatepicker) {
            console.error("AzarDatepicker library is not loaded.");
            return;
        }

        document.querySelectorAll(".persian-datepicker").forEach(function (input) {
            if (input._azarDatepicker || input.disabled || input.readOnly) {
                return;
            }

            var picker = window.AzarDatepicker.init({
                selector: input,
                calendar: "jalali",
                inputFormat: "YYYY/MM/DD",
                outputFormat: "YYYY/MM/DD",
                closeOnSelect: true,
                darkMode: "auto"
            });

            input._azarDatepicker = picker;

            // کتابخانه به‌صورت پیش‌فرض readonly می‌کند؛ ورود دستی را فعال می‌کنیم.
            input.removeAttribute("readonly");

            input.addEventListener("input", function () {
                input.setCustomValidity("");
            });

            input.addEventListener("blur", function () {
                validateDate(input);
            });

            var form = input.closest("form");

            if (form && !form._persianDateValidationAttached) {
                form._persianDateValidationAttached = true;

                form.addEventListener("submit", function (event) {
                    var valid = true;

                    form.querySelectorAll(".persian-datepicker").forEach(function (field) {
                        if (!validateDate(field)) {
                            valid = false;
                        }
                    });

                    if (!valid) {
                        event.preventDefault();

                        var firstInvalid = form.querySelector(".persian-datepicker:invalid");
                        if (firstInvalid) {
                            firstInvalid.reportValidity();
                            firstInvalid.focus();
                        }
                    }
                });
            }
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initializePersianDatepickers);
    } else {
        initializePersianDatepickers();
    }
})();