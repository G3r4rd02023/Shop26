let sdkPromise;

async function cargarSdk(clientId) {
    if (window.paypal) {
        return;
    }

    if (!sdkPromise) {
        sdkPromise = new Promise((resolve, reject) => {
            const script = document.createElement("script");
            const parametros = new URLSearchParams({
                "client-id": clientId,
                currency: "USD",
                intent: "capture",
                components: "buttons"
            });

            script.src = `https://www.paypal.com/sdk/js?${parametros}`;
            script.onload = resolve;
            script.onerror = () => {
                sdkPromise = undefined;
                script.remove();
                reject(new Error("No se pudo cargar PayPal."));
            };
            document.head.appendChild(script);
        });
    }

    await sdkPromise;
}

export async function renderizarBotones(referenciaDotNet, clientId) {
    await cargarSdk(clientId);

    const contenedor = document.getElementById("paypal-buttons");
    if (!contenedor) {
        return;
    }

    contenedor.replaceChildren();
    await window.paypal.Buttons({
        createOrder: async () => {
            const resultado = await referenciaDotNet.invokeMethodAsync("CrearOrdenPaypal");
            if (!resultado.success || !resultado.orderId) {
                throw new Error(resultado.message || "No se pudo iniciar el pago.");
            }

            return resultado.orderId;
        },
        onApprove: async (data, actions) => {
            const resultado = await referenciaDotNet.invokeMethodAsync("CapturarPagoPaypal", data.orderID);
            if (!resultado.success) {
                return actions?.restart?.();
            }

            contenedor.innerHTML = "<p class=\"alert alert-success\">Pago confirmado. Actualizando el pedido…</p>";
        },
        onCancel: async () => {
            await referenciaDotNet.invokeMethodAsync("AvisarCancelacionPaypal");
        },
        onError: async () => {
            await referenciaDotNet.invokeMethodAsync("AvisarErrorPaypal");
        }
    }).render(contenedor);
}
