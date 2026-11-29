(() => {
    const layoutConfig = document.getElementById("layoutConfig");
                const badge = document.getElementById("mensajesNoLeidosBadge");

                async function actualizarMensajesNoLeidos() {
                    try {
            const response = await fetch(layoutConfig.dataset.unreadMessagesUrl);
                        if (!response.ok) return;

                        const data = await response.json();
                        const cantidad = Number(data.cantidad || 0);

                        if (badge) {
                            badge.textContent = cantidad > 9 ? "+9" : cantidad.toString();
                            badge.hidden = cantidad === 0;
                        }
                    } catch (error) {
                        console.error("No se pudo actualizar mensajes no leídos:", error);
                    }
                }

                actualizarMensajesNoLeidos();
                setInterval(actualizarMensajesNoLeidos, 10000);
            })();
