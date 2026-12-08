window.oneClickTheme = {
    init: () => {
        const theme = localStorage.getItem("oneclick-theme") || "light";
        apply(theme);
        return theme === "dark";
    },
    set: (dark) => {
        const theme = dark ? "dark" : "light";
        apply(theme);
        localStorage.setItem("oneclick-theme", theme);
    }
};

function apply(theme) {
    document.documentElement.dataset.theme = theme;
    document.documentElement.dataset.bsTheme = theme;
}
