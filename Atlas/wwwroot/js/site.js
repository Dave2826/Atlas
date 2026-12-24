// Atajos de captura para toda la pagina

// El cursor empieza en el primer campo de los formularios
document.querySelector('main form[method="post"] :is(input:not([type="hidden"]):not([type="radio"]):not([type="submit"]), textarea, select)')?.focus();

// Buscador instantaneo para tablas con data-quick-filter="#id-del-campo"
document.querySelectorAll('table[data-quick-filter]').forEach(table => {
    const box = document.querySelector(table.dataset.quickFilter);
    const plain = text => text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();
    box?.addEventListener('input', () => {
        const words = plain(box.value).split(/\s+/);
        table.querySelectorAll('tbody tr').forEach(row => {
            const text = plain(row.textContent);
            row.hidden = !words.every(word => text.includes(word));
        });
    });
});

// Alta rapida (marca, tipo) sin salir del formulario
document.querySelectorAll('[data-quick-add]').forEach(button => button.addEventListener('click', async () => {
    const name = prompt('Nombre del nuevo ' + button.dataset.label + ':');
    if (!name || !name.trim()) return;

    const body = new FormData();
    body.append('name', name);
    body.append('__RequestVerificationToken', button.form.querySelector('[name="__RequestVerificationToken"]').value);

    const response = await fetch(button.dataset.url, { method: 'POST', body });
    if (!response.ok) {
        alert(response.status === 400 ? await response.text() : 'No se pudo guardar. Recarga la página.');
        return;
    }

    const item = await response.json();
    const select = document.getElementById(button.dataset.quickAdd);
    if (![...select.options].some(o => o.value == item.id)) select.add(new Option(item.name, item.id));
    select.value = item.id;
}));
