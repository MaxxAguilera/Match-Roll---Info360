document.getElementById('formRegistro')?.addEventListener('submit', function (event) {
    const edadInput = document.getElementById('edad');
    const edad = Number(edadInput.value);

    if (edad < 1 || edad > 100) {
        event.preventDefault();
        alert('La edad debe estar entre 1 y 100 años.');
        edadInput.focus();
    }
    });
