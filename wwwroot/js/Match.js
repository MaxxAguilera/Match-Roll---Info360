const matchRoot = document.querySelector(".match-layout");
const usuarios = JSON.parse(document.getElementById("datosUsuarios").dataset.usuarios);
    const matchModal = document.getElementById("matchModal");
    const cerrarMatchModalBtn = document.getElementById("cerrarMatchModalBtn");
    const chatMatchModalBtn = document.getElementById("chatMatchModalBtn");
    let ultimoMatchUsuario = null;

    function abrirMatchModal(usuario = null) {
        ultimoMatchUsuario = usuario;
        if (!matchModal) return;
        matchModal.classList.add("show");
        matchModal.setAttribute("aria-hidden", "false");
    }

    function cerrarMatchModal() {
        if (!matchModal) return;
        matchModal.classList.remove("show");
        matchModal.setAttribute("aria-hidden", "true");
    }

    if (cerrarMatchModalBtn) {
        cerrarMatchModalBtn.addEventListener("click", cerrarMatchModal);
    }

    if (chatMatchModalBtn) {
        chatMatchModalBtn.addEventListener("click", () => {
            if (ultimoMatchUsuario) {
                const params = new URLSearchParams({
                    idOtroUsuario: ultimoMatchUsuario.idUsuario,
                    apodo: ultimoMatchUsuario.apodo || "Usuario"
                });
                window.location.href = matchRoot.dataset.chatUrl + `?${params.toString()}`;
                return;
            }
            window.location.href = matchRoot.dataset.chatUrl;
        });
    }

    document.addEventListener("click", (event) => {
        if (event.target === matchModal) {
            cerrarMatchModal();
        }
    });

    const videoContainer = document.getElementById("videoContainer");
    const toggles = document.querySelectorAll('.match-combobox-toggle');
    const filtros = {
        edad: null,
        instrumento: null,
        ubicacion: null,
        genero: null
    };

    const normalizarTexto = (valor) =>
        (valor ?? "")
            .toString()
            .trim()
            .toLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/[^a-z0-9]/g, "");

    const coincideRangoEdad = (edad, rango) => {
        if (!rango) return true;
        const numero = Number(edad) || 0;

        if (rango === "18-25") return numero >= 18 && numero <= 25;
        if (rango === "26-35") return numero >= 26 && numero <= 35;
        if (rango === "36-45") return numero >= 36 && numero <= 45;
        if (rango === "45+") return numero >= 45;

        return true;
    };

    const coincideInstrumento = (usuarioInstrumento, filtro) => {
        if (!filtro) return true;
        const valorUsuario = normalizarTexto(usuarioInstrumento);
        const valorFiltro = normalizarTexto(filtro);

        if (!valorUsuario || !valorFiltro) return false;
        return valorUsuario.includes(valorFiltro) || valorFiltro.includes(valorUsuario);
    };

    const usuarioCumpleFiltros = (usuario, busqueda = "") => {
        const coincideBusqueda = !busqueda || (usuario.apodo || "").toLowerCase().includes(busqueda);
        const coincideEdad = coincideRangoEdad(usuario.edad, filtros.edad);
        const coincideInstrumentoPerfil = coincideInstrumento(usuario.instrumentoPrincipal, filtros.instrumento);
        const coincideUbicacion = !filtros.ubicacion || Number(usuario.idUbicacion) === Number(filtros.ubicacion);
        const coincideGenero = !filtros.genero || normalizarTexto(usuario.genero) === normalizarTexto(filtros.genero);

        return coincideBusqueda && coincideEdad && coincideInstrumentoPerfil && coincideUbicacion && coincideGenero;
    };

    let listaFiltrada = [...usuarios];
    function mostrarMensajeSinPerfiles(mensaje = "¡Ya viste todos los perfiles disponibles!") {
        if (perfilSeccion) perfilSeccion.classList.add("perfil-seccion--sin-perfiles");
        if (mensajeFinal) {
            mensajeFinal.textContent = mensaje;
            mensajeFinal.hidden = false;
        }
    }

    function aplicarFiltros() {
        const busqueda = (buscador?.value || "").trim().toLowerCase();

        listaFiltrada = usuarios.filter(usuario => usuarioCumpleFiltros(usuario, busqueda));
        indiceUsuario = 0;

        if (listaFiltrada.length === 0) {
            mostrarMensajeSinPerfiles("No hay perfiles con esos filtros.");
            return;
        }

        if (perfilSeccion) perfilSeccion.classList.remove("perfil-seccion--sin-perfiles");
        if (mensajeFinal) mensajeFinal.hidden = true;
        mostrarUsuario();
    }

    toggles.forEach(button => {
        const menu = button.nextElementSibling;
        const value = button.querySelector('.match-combobox-value');

        button.addEventListener('click', () => {
            const isOpen = menu.classList.contains('open');
            document.querySelectorAll('.match-menu').forEach(m => m.classList.remove('open'));
            if (!isOpen) {
                menu.classList.add('open');
            }
        });

        menu.querySelectorAll('.match-menu-item').forEach(item => {
            item.addEventListener('click', () => {
                const selectedValue = item.dataset.bsValue;
                const filterName = button.dataset.bsName;
                filtros[filterName] = selectedValue || null;
                value.textContent = item.textContent;
                menu.classList.remove('open');
                aplicarFiltros();
            });
        });
    });

    document.addEventListener('click', (event) => {
        if (!event.target.closest('.match-combobox-toggle') && !event.target.closest('.match-menu-item')) {
            document.querySelectorAll('.match-menu').forEach(m => m.classList.remove('open'));
        }
    });

    const video = document.getElementById("videoPerfil");
    const sinVideo = document.getElementById("sinVideo");
    const nombre = document.getElementById("nombrePerfil");
    const biografia = document.getElementById("biografiaPerfil");
    const fechaNacimiento = document.getElementById("fechaNacimiento");
    const instrumento = document.getElementById("instrumentoPerfil");
    const etiquetas = document.getElementById("etiquetasPerfil");
    const contadorVideos = document.getElementById("contadorVideos");

    const btnLike = document.getElementById("btnLike");
    const btnDislike = document.getElementById("btnDislike");
    const btnAnterior = document.getElementById("videoAnterior");
    const btnSiguiente = document.getElementById("videoSiguiente");

    const mensajeFinal = document.getElementById("mensajeFinal");
    const perfilSeccion = document.querySelector(".perfil-seccion");
    const buscador = document.getElementById("buscarPerfil");

    let indiceUsuario = 0;
    let indiceVideo = 0;

    function normalizarVideoUrl(url) {
        const value = (url || "").trim();
        if (!value) return "";

        const youtubeMatch = value.match(/(?:https?:\/\/)?(?:www\.)?(?:youtube\.com\/(?:watch\?v=|embed\/)|youtu\.be\/|youtube-nocookie\.com\/embed\/)([A-Za-z0-9_-]{11})/i);
        if (youtubeMatch) {
            const videoId = youtubeMatch[1];
            return `https://www.youtube-nocookie.com/embed/${videoId}?autoplay=1&mute=1&rel=0&modestbranding=1&showinfo=0&controls=0&playsinline=1&enablejsapi=1`;
        }

        return value;
    }

    function mostrarVideo() {
        const usuario = listaFiltrada[indiceUsuario];
        if (!usuario) {
            if (videoContainer) videoContainer.innerHTML = "";
            if (sinVideo) sinVideo.hidden = false;
            if (contadorVideos) contadorVideos.textContent = "0 videos";
            return;
        }

        const media = [];
        const urlPrincipal = (usuario.videoPrincipal || "").trim();
        if (urlPrincipal) media.push(urlPrincipal);

        if (media.length === 0) {
            if (videoContainer) videoContainer.innerHTML = "";
            if (sinVideo) sinVideo.hidden = false;
            if (contadorVideos) contadorVideos.textContent = "0 videos";
            if (btnAnterior) btnAnterior.hidden = true;
            if (btnSiguiente) btnSiguiente.hidden = true;
            return;
        }

        indiceVideo = (indiceVideo + media.length) % media.length;
        const rawUrl = (media[indiceVideo] || "").trim();
        const url = normalizarVideoUrl(rawUrl);

        if (sinVideo) sinVideo.hidden = true;
        if (videoContainer) videoContainer.innerHTML = "";

        const isYoutube = url.includes("youtube.com/embed/") || url.includes("youtube-nocookie.com/embed/");

        if (isYoutube) {
            const iframe = document.createElement("iframe");
            iframe.src = url;
            iframe.title = "Video del perfil";
            iframe.allow = "accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share; fullscreen";
            iframe.allowFullscreen = true;
            iframe.referrerPolicy = "strict-origin-when-cross-origin";
            iframe.style.width = "100%";
            iframe.style.height = "100%";
            iframe.style.border = "0";
            iframe.style.borderRadius = "16px";
            if (videoContainer) videoContainer.appendChild(iframe);
        } else {
            const videoEl = document.createElement("video");
            videoEl.controls = true;
            videoEl.autoplay = true;
            videoEl.muted = true;
            videoEl.playsInline = true;
            videoEl.src = url;
            videoEl.style.width = "100%";
            videoEl.style.height = "100%";
            videoEl.style.borderRadius = "16px";
            if (videoContainer) videoContainer.appendChild(videoEl);
        }

        if (contadorVideos) contadorVideos.textContent = `${indiceVideo + 1} / ${media.length}`;
        if (btnAnterior) btnAnterior.hidden = media.length <= 1;
        if (btnSiguiente) btnSiguiente.hidden = media.length <= 1;
    }

    function mostrarUsuario() {
        if (indiceUsuario >= listaFiltrada.length) {
            mostrarMensajeSinPerfiles();
            return;
        }

        const usuario = listaFiltrada[indiceUsuario];

        nombre.textContent = `${usuario.apodo || "Usuario"} (${usuario.edad ?? "Edad no indicada"})`;
        biografia.textContent = usuario.biografia || "Sin descripción";
        instrumento.textContent = "Instrumento: " + (usuario.instrumentoPrincipal || "No especificado");

        const etiquetasUsuario = usuario.etiquetas || [];

        etiquetas.replaceChildren();

        if (etiquetasUsuario.length > 0) {
            etiquetasUsuario.forEach((texto, index) => {
                const etiqueta = document.createElement("span");
                etiqueta.className = "etiqueta" + (index === 0 ? " primary" : "");
                etiqueta.textContent = texto;
                etiquetas.appendChild(etiqueta);
            });
        } else {
            const etiqueta = document.createElement("span");
            etiqueta.className = "etiqueta primary";
            etiqueta.textContent = "Sin etiqueta";
            etiquetas.appendChild(etiqueta);
        }

        indiceVideo = 0;
        mostrarVideo();
    }

    function siguienteUsuario() {
        indiceUsuario++;

        if (indiceUsuario >= listaFiltrada.length) {
            mostrarMensajeSinPerfiles();
            return;
        }

        mostrarUsuario();
    }

    if (btnAnterior) btnAnterior.addEventListener("click", () => {
        indiceVideo--;
        mostrarVideo();
    });

    if (btnSiguiente) btnSiguiente.addEventListener("click", () => {
        indiceVideo++;
        mostrarVideo();
    });

    if (btnLike) {
        btnLike.addEventListener("click", async () => {
            const usuarioActual = listaFiltrada[indiceUsuario];
            if (!usuarioActual) return;

            btnLike.disabled = true;

            try {
                const response = await fetch(matchRoot.dataset.likeUrl, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ idUsuarioReceptor: usuarioActual.idUsuario })
                });

                if (!response.ok) {
                    throw new Error("No se pudo registrar el like");
                }

                const data = await response.json();

                if (data.hayMatch) {
                    abrirMatchModal(usuarioActual);
                }
                siguienteUsuario();
            } catch (error) {
                console.error("Error al registrar el like:", error);
                alert("Ocurrió un error al registrar el like.");
            } finally {
                btnLike.disabled = false;
            }
        });
    }

    if (btnDislike) btnDislike.addEventListener("click", siguienteUsuario);
    if (buscador) buscador.addEventListener("input", aplicarFiltros);

    aplicarFiltros();
