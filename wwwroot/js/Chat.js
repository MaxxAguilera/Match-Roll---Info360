    const chatPage = document.querySelector(".chat-page");
    const datosChatsDesdeServidor = JSON.parse(chatPage.dataset.chats);
    const idUsuarioActual = Number(chatPage.dataset.currentUserId);
    const idChatSeleccionado = chatPage.dataset.selectedChatId
        ? Number(chatPage.dataset.selectedChatId)
        : null;
    const idOtroUsuario = chatPage.dataset.otherUserId
        ? Number(chatPage.dataset.otherUserId)
        : null;
    const apodoSeleccionado = chatPage.dataset.selectedNickname || "";
    const chatList = document.getElementById("chatList");
    const chatMessages = document.getElementById("chatMessages");
    const chatTitle = document.getElementById("chatTitle");
    const chatHeaderAvatar = document.getElementById("chatHeaderAvatar");
    const messageInput = document.getElementById("messageInput");
    const sendMessageButton = document.getElementById("sendMessageButton");
    const chatSearchInput = document.getElementById("chatSearchInput");

    const chats = datosChatsDesdeServidor.map(chat => ({
        id: chat.idChat,
        idOtroUsuario: chat.idOtroUsuario,
        name: chat.apodo || "Usuario",
        ultimoMensaje: chat.ultimoMensaje || "Sin mensajes",
        mensajesNoLeidos: Number(chat.mensajesNoLeidos || 0),
        messages: []
    }));

    let chatActivo = idChatSeleccionado ?? (chats[0]?.id ?? 0);

    function ponerFotoPerfil(avatar, idUsuario) {
        if (!avatar) return;

        avatar.replaceChildren();
        avatar.classList.remove("chat-avatar--with-photo");
        if (!idUsuario || idUsuario <= 0) return;

        const fotoUrl = new URL(chatPage.dataset.profilePhotoUrl, window.location.origin);
        fotoUrl.searchParams.set("id", idUsuario);

        const imagen = document.createElement("img");
        imagen.alt = "";
        imagen.src = fotoUrl.toString();
        imagen.addEventListener("error", () => {
            avatar.classList.remove("chat-avatar--with-photo");
            imagen.remove();
        }, { once: true });

        avatar.classList.add("chat-avatar--with-photo");
        avatar.appendChild(imagen);
    }

    function obtenerChatActivo() {
        return chats.find(c => c.id === chatActivo) ?? chats[0] ?? null;
    }

    async function cargarMensajesDelChat(idChat) {
        if (!idChat) return;

        try {
            const response = await fetch(`${chatPage.dataset.messagesUrl}?idChat=${idChat}`);
            if (!response.ok) return;

            const mensajes = await response.json();
            const chat = chats.find(c => c.id === idChat);
            if (!chat) return;

            chat.messages = mensajes.map(m => ({
                remitente: Number(m.idUsuarioEmisor) === Number(idUsuarioActual) ? "yo" : "otro",
                texto: m.contenido,
                fechaEnvio: m.fechaEnvio
            }));

            if (chat.messages.length > 0) {
                chat.ultimoMensaje = chat.messages[chat.messages.length - 1].texto;
            }

            await fetch(chatPage.dataset.markReadUrl, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ idChat: idChat })
            });

            chat.mensajesNoLeidos = 0;
            renderChatList(chats);
            renderMensajes();
        } catch (error) {
            console.error("Error al cargar mensajes:", error);
        }
    }

    function filtrarChats() {
        const texto = (chatSearchInput.value || "").trim().toLowerCase();
        const lista = texto
            ? chats.filter(chat => (chat.name || "").toLowerCase().includes(texto))
            : chats;

        renderChatList(lista);
    }

    function renderChatList(listaChats) {
        chatList.innerHTML = "";

        if (!listaChats.length) {
            const vacio = document.createElement("div");
            vacio.className = "chat-empty-state";
            vacio.textContent = "No hay chats";
            chatList.appendChild(vacio);
            return;
        }

        listaChats.forEach((chat) => {
            const item = document.createElement("button");
            item.type = "button";
            item.className = "chat-item" + (chat.id === chatActivo ? " active" : "");
            item.innerHTML = `
                <div class="chat-avatar"></div>
                <div class="chat-item__meta">
                    <strong>${chat.name}</strong>
                    <span>${chat.ultimoMensaje || "Sin mensajes"}</span>
                </div>
                ${chat.mensajesNoLeidos > 0
                    ? `<span class="chat-item__badge">${chat.mensajesNoLeidos}</span>`
                    : ""}
            `;

            ponerFotoPerfil(item.querySelector(".chat-avatar"), chat.idOtroUsuario);

            item.addEventListener("click", () => {
                chatActivo = chat.id;
                    ponerFotoPerfil(chatHeaderAvatar, chat.idOtroUsuario);
                renderChatList(chats);
                cargarMensajesDelChat(chat.id);
            });

            chatList.appendChild(item);
        });
    }

    function renderMensajes() {
        const chat = obtenerChatActivo();
        if (!chat) {
            chatMessages.innerHTML = "";
            chatTitle.textContent = "Seleccioná un chat";
            return;
        }

        chatTitle.textContent = chat.name;
        ponerFotoPerfil(chatHeaderAvatar, chat.idOtroUsuario);
        chatMessages.innerHTML = "";

        if (!chat.messages.length) {
            const empty = document.createElement("div");
            empty.className = "chat-empty-messages";
            empty.textContent = "Todavía no hay mensajes.";
            chatMessages.appendChild(empty);
            return;
        }

        chat.messages.forEach((mensaje) => {
            const bubble = document.createElement("div");
            bubble.className = "chat-bubble " + (mensaje.remitente === "yo" ? "chat-bubble--outgoing" : "chat-bubble--incoming");
            bubble.textContent = mensaje.texto;
            chatMessages.appendChild(bubble);
        });

        chatMessages.scrollTop = chatMessages.scrollHeight;
    }

    async function enviarMensaje() {
        const texto = (messageInput.value || "").trim();
        if (!texto) return;

        const chat = obtenerChatActivo();
        if (!chat) return;

        try {
            let idChatReal = Number(chat.id);

            if (chat.idOtroUsuario > 0) {
                const chatResponse = await fetch(`${chatPage.dataset.chatByUsersUrl}?idOtroUsuario=${chat.idOtroUsuario}`);
                if (!chatResponse.ok) {
                    throw new Error("No se pudo obtener el chat");
                }

                const datosChat = await chatResponse.json();
                idChatReal = Number(datosChat.idChat);
                chat.id = idChatReal;
            }

            if (idChatReal <= 0) {
                throw new Error("El chat no es válido");
            }

            const response = await fetch(chatPage.dataset.saveMessageUrl, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    idChat: idChatReal,
                    idUsuarioEmisor: idUsuarioActual,
                    contenido: texto
                })
            });

            if (!response.ok) {
                throw new Error('No se pudo guardar el mensaje');
            }

            chat.messages.push({ remitente: "yo", texto: texto });
            chat.ultimoMensaje = texto;
            messageInput.value = "";
            renderChatList(chats);
            renderMensajes();
            await cargarMensajesDelChat(chat.id);
        } catch (error) {
            console.error("Error al enviar mensaje:", error);
            alert("No se pudo enviar el mensaje.");
        }
    }

    if (apodoSeleccionado && apodoSeleccionado !== "") {
        const chatDesdeMatch = chats.find(c => c.id === idChatSeleccionado || Number(c.idOtroUsuario) === Number(idOtroUsuario));
        if (!chatDesdeMatch) {
            chats.unshift({
                id: idChatSeleccionado ?? Date.now(),
                idOtroUsuario: Number(idOtroUsuario) || 0,
                name: apodoSeleccionado,
                ultimoMensaje: "Nuevo match",
                messages: []
            });
        } else {
            chatDesdeMatch.name = apodoSeleccionado;
            chatDesdeMatch.ultimoMensaje = "Nuevo match";
        }
        chatActivo = chats[0]?.id ?? 0;
    }

    sendMessageButton.addEventListener("click", enviarMensaje);
    messageInput.addEventListener("keydown", (event) => {
        if (event.key === "Enter") {
            enviarMensaje();
        }
    });

    chatSearchInput.addEventListener("input", filtrarChats);

    if (chats.length === 0) {
        chatTitle.textContent = "Todavía no tenés chats";
    }

    renderChatList(chats);
    if (chatActivo) {
        cargarMensajesDelChat(chatActivo);
    }
