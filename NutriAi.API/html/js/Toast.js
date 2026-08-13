
(function () {
    const ICONS = {
        success: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M20 6 9 17l-5-5"/></svg>',
        error: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M15 9l-6 6M9 9l6 6"/></svg>',
        info: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M12 16v-5M12 8h.01"/></svg>'
    };

    function ensureContainer() {
        let container = document.getElementById("toast-container");
        if (!container) {
            container = document.createElement("div");
            container.id = "toast-container";
            document.body.appendChild(container);
        }
        return container;
    }

    window.showToast = function (message, type = "info", duration = 4000) {
        const container = ensureContainer();

        const toast = document.createElement("div");
        toast.className = `toast ${type}`;

        toast.innerHTML = `
      <span class="toast-icon">${ICONS[type] || ICONS.info}</span>
      <span class="toast-message"></span>
      <button class="toast-close" aria-label="Kapat">&times;</button>
    `;
        toast.querySelector(".toast-message").textContent = message;

        const remove = () => {
            toast.classList.add("closing");
            toast.addEventListener("animationend", () => toast.remove(), { once: true });
        };

        toast.querySelector(".toast-close").addEventListener("click", remove);
        container.appendChild(toast);

        if (duration > 0) {
            setTimeout(remove, duration);
        }

        return toast;
    };
})();