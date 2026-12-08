(function () {
    const storageKey = "oneclick-theme";
    const stored = () => localStorage.getItem(storageKey) || "light";

    function apply(theme) {
        document.documentElement.dataset.theme = theme;
        document.documentElement.dataset.bsTheme = theme;
    }

    // Aplica el tema guardado en cuanto el documento existe, antes de pintar,
    // para que las cargas completas no muestren un destello del modo claro.
    apply(stored());

    // La navegación mejorada de Blazor reemplaza los atributos de <html> con los
    // del documento nuevo (que no trae el tema). Lo restauramos tras cada navegación.
    // El evento se registra en el objeto Blazor, que se carga al final del body,
    // por eso esperamos a DOMContentLoaded.
    let listening = false;
    function listenForEnhancedNavigation() {
        if (listening) {
            return;
        }

        if (window.Blazor && typeof window.Blazor.addEventListener === "function") {
            window.Blazor.addEventListener("enhancedload", () => apply(stored()));
            listening = true;
        }
    }

    listenForEnhancedNavigation();
    document.addEventListener("DOMContentLoaded", listenForEnhancedNavigation);
    window.addEventListener("load", listenForEnhancedNavigation);

    // Al volver con el botón atrás/adelante desde la caché del navegador.
    window.addEventListener("pageshow", () => apply(stored()));

    window.oneClickTheme = {
        init: () => {
            const theme = stored();
            apply(theme);
            return theme === "dark";
        },
        set: (dark) => {
            const theme = dark ? "dark" : "light";
            apply(theme);
            localStorage.setItem(storageKey, theme);
        }
    };
})();
