/* Progressive enhancement for static SSR account password fields (Roadmap R8.4; RV-11, RV-44).
   Adds a Show/Hide password icon button inside each [data-zauber-pw] wrapper so pages rendered without JavaScript
   never show a dead button. Idempotent across Blazor enhanced navigation. */
(function () {
    "use strict";

    function enhancePasswordFields() {
        var wrappers = document.querySelectorAll("[data-zauber-pw]");
        for (var i = 0; i < wrappers.length; i++) {
            var wrapper = wrappers[i];
            if (wrapper.dataset.zauberPwReady === "1") {
                continue;
            }

            var input = wrapper.querySelector('input[type="password"], input[type="text"]');
            if (!input) {
                continue;
            }

            wrapper.dataset.zauberPwReady = "1";
            wrapper.classList.add("has-toggle");

            var showLabel = wrapper.dataset.showLabel || "Show password";
            var hideLabel = wrapper.dataset.hideLabel || "Hide password";

            var button = document.createElement("button");
            button.type = "button";
            button.className = "rz-button rz-button-md rz-variant-text rz-base rz-shade-default rz-button-icon-only zauber-account-pw-toggle";
            button.setAttribute("aria-label", showLabel);
            button.title = showLabel;
            if (input.id) {
                button.setAttribute("aria-controls", input.id);
            }

            var box = document.createElement("span");
            box.className = "rz-button-box";

            var icon = document.createElement("i");
            icon.className = "notranslate rz-button-icon-left rzi";
            icon.setAttribute("aria-hidden", "true");
            icon.textContent = "visibility";

            box.appendChild(icon);
            button.appendChild(box);
            wrapper.appendChild(button);

            button.addEventListener("click", (function (inp, btn, ic, showTxt, hideTxt) {
                return function () {
                    var showing = inp.type === "text";
                    inp.type = showing ? "password" : "text";
                    var nextLabel = showing ? showTxt : hideTxt;
                    btn.setAttribute("aria-label", nextLabel);
                    btn.title = nextLabel;
                    ic.textContent = showing ? "visibility" : "visibility_off";
                };
            })(input, button, icon, showLabel, hideLabel));
        }
    }

    var enhancedBound = false;

    function bindEnhancedLoad() {
        if (!enhancedBound && window.Blazor && typeof window.Blazor.addEventListener === "function") {
            enhancedBound = true;
            window.Blazor.addEventListener("enhancedload", enhancePasswordFields);
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", function () {
            enhancePasswordFields();
            bindEnhancedLoad();
        });
    } else {
        enhancePasswordFields();
        bindEnhancedLoad();
    }

    window.addEventListener("load", bindEnhancedLoad);
})();
