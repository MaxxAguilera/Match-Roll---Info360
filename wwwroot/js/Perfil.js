document.getElementById('fotoPerfil')?.addEventListener('change', function () {
            if (!this.files || !this.files[0]) return;

            let preview = document.getElementById('perfilFotoPreview');
            if (!preview || preview.tagName !== 'IMG') {
                preview = document.createElement('img');
                preview.id = 'perfilFotoPreview';
                preview.className = 'avatar-img';
                preview.alt = 'Vista previa de foto de perfil';
                document.querySelector('.perfil-avatar-bootstrap')?.replaceChildren(preview);
            }

            preview.src = URL.createObjectURL(this.files[0]);
        });
