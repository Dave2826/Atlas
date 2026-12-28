// Atajos de captura para toda la pagina

// En computadora el cursor empieza en el primer campo; en celular no, para no abrir el teclado solo
// Si la pantalla ya marco su campo (el codigo en Vender y Apartar), se queda ahi
if (matchMedia('(pointer: fine)').matches && !document.querySelector('main [autofocus]')) {
    document.querySelector('main form[method="post"] :is(input:not([type="hidden"]):not([type="radio"]):not([type="submit"]), textarea)')?.focus();
}

const plain = text => text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();

// Buscador instantaneo para tablas con data-quick-filter="#id-del-campo"
document.querySelectorAll('table[data-quick-filter]').forEach(table => {
    const box = document.querySelector(table.dataset.quickFilter);
    box?.addEventListener('input', () => {
        const words = plain(box.value).split(/\s+/);
        table.querySelectorAll('tbody tr').forEach(row => {
            // Se busca en los datos, no en los botones del renglon
            const text = plain([...row.cells].filter(c => !c.classList.contains('botones')).map(c => c.textContent).join(' '));
            row.hidden = !words.every(word => text.includes(word));
        });
    });
});

// La misma regla que TextRules.cs, para que se vea como va a quedar
const SIZE_WORDS = ['XCH', 'CH', 'XG', 'XXG', 'XXXG'];
function formatText(value, kind) {
    const words = value.trim().split(/\s+/).filter(Boolean);
    let start = true;
    return words.map((word, i) => {
        const letters = (word.match(/\p{L}/gu) || []).length;
        if (letters >= 2 && !/[1-9]/.test(word)) word = word.replace(/0/g, 'o');
        const upper = word.toLocaleUpperCase('es-MX');
        const capital = w => w.replace(/^([^\p{L}\p{N}]*)(\p{L})/u, (m, before, letter) => before + letter.toLocaleUpperCase('es-MX'));
        if (SIZE_WORDS.includes(upper) || (kind === 'nombre' && word.includes('&'))) word = upper;
        else if (kind === 'nombre') {
            const lower = word.toLocaleLowerCase('es-MX');
            if (i > 0 && ['de', 'del', 'y', 'para', 'la', 'el', 'con'].includes(lower)) word = lower;
            else if (!(word.length <= 3 && word === upper)) word = capital(lower);
        } else {
            word = word.toLocaleLowerCase('es-MX');
            if (start) word = capital(word);
        }
        start = word.endsWith('.');
        return word;
    }).join(' ');
}

// Se acomoda al salir del campo
document.addEventListener('focusout', event => {
    const field = event.target;
    if (field.dataset?.text && field.value) field.value = formatText(field.value, field.dataset.text);
});

// Frases recomendadas que se agregan a la descripcion
document.querySelectorAll('[data-append]').forEach(group => group.addEventListener('click', event => {
    const chip = event.target.closest('button');
    if (!chip) return;
    const field = document.getElementById(group.dataset.append);
    const current = field.value.trim().replace(/\.$/, '');
    if (plain(current).includes(plain(chip.textContent))) return;
    field.value = formatText(current ? current + '. ' + chip.textContent : chip.textContent, 'frase');
}));

function element(tag, className, text) {
    const node = document.createElement(tag);
    node.className = className;
    if (text) node.textContent = text;
    if (tag === 'button') node.type = 'button';
    return node;
}

// Dibujo de cada prenda o departamento segun su nombre. El primero que coincide gana
const ICONS = [
    ['panalero', 'panalero'], ['mameluco', 'mameluco'], ['pijama', 'pijama'], ['conjunto', 'conjunto'],
    ['sudadera', 'sudadera'], ['sueter', 'sueter'], ['chamarra', 'chamarra'], ['rompevientos', 'chamarra'],
    ['abrigo', 'abrigo'], ['gabardina', 'abrigo'], ['saco', 'saco'], ['traje de bano', 'banio'], ['traje', 'saco'],
    ['chaleco', 'chaleco'], ['torero', 'torero'], ['bolero', 'torero'], ['capa', 'capa'], ['poncho', 'capa'], ['chal', 'capa'],
    ['blusa', 'blusa'], ['camisa', 'camisa'], ['polo', 'polo'], ['playera', 'playera'], ['top', 'top'], ['ombliguera', 'top'],
    ['vestido', 'vestido'], ['falda', 'falda'], ['jeans', 'jeans'], ['mezclilla', 'jeans'], ['jogger', 'pants'], ['pants', 'pants'],
    ['legg', 'leggins'], ['mallon', 'leggins'], ['short', 'short'], ['bermuda', 'short'], ['pantalon', 'pantalon'], ['bata', 'bata'],
    ['overol', 'overol'], ['jumper', 'overol'], ['bikini', 'banio'], ['cobertor', 'cobija'], ['cobija', 'cobija'], ['frazada', 'cobija'],
    ['gorra', 'gorra'], ['gorro', 'gorro'], ['bufanda', 'bufanda'], ['pashmina', 'pashmina'], ['calcet', 'calcetines'],
    ['bebe', 'mameluco'], ['ninas', 'vestido'], ['ninos', 'short'], ['dama', 'blusa'], ['caballero', 'camisa'],
    ['adulto', 'sueter'], ['accesorios', 'gorra']
];
const GARMENTS = ['Abrigo', 'Bata', 'Bermuda', 'Blusa', 'Bufanda', 'Calcetines', 'Camisa', 'Capa', 'Chaleco', 'Chal', 'Chamarra',
    'Conjunto', 'Falda', 'Gabardina', 'Gorra', 'Gorro', 'Jeans', 'Jogger', 'Jumper', 'Leggins', 'Mallones', 'Mameluco', 'Overol',
    'Pañalero', 'Pantalón', 'Pants', 'Pashmina', 'Pijama', 'Playera', 'Playera tipo polo', 'Poncho', 'Rompevientos', 'Saco', 'Short',
    'Sudadera', 'Suéter', 'Top', 'Torero', 'Traje', 'Traje de baño', 'Vestido'];

function garmentIcon(name) {
    const text = plain(name);
    // La palabra debe empezar ahi ("chal" no es "chaleco" por el orden; "top" no sale de "laptop")
    const found = ICONS.find(([word]) => new RegExp('\\b' + word).test(text));
    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    svg.setAttribute('class', 'prenda');
    svg.setAttribute('aria-hidden', 'true');
    const use = document.createElementNS('http://www.w3.org/2000/svg', 'use');
    use.setAttribute('href', '/img/prendas.svg#' + (found ? found[1] : 'percha'));
    svg.append(use);
    return svg;
}

document.querySelectorAll('[data-icon]').forEach(item => item.prepend(garmentIcon(item.dataset.icon)));

// Listas <select data-chips="marca"> como botones. El select sigue siendo el que se envia.
// data-url permite dar de alta una opcion sin salir del formulario.
// data-filter="departamento" solo muestra las opciones (data-group) del departamento elegido.
const VISIBLE = 8;

document.querySelectorAll('select[data-chips]').forEach(select => {
    const label = select.dataset.chips;
    const box = element('div', 'opciones');
    box.setAttribute('role', 'group');
    box.setAttribute('aria-label', label);
    select.after(box);
    select.hidden = true;
    const filter = select.dataset.filter ? document.getElementById(select.dataset.filter) : null;
    let showAll = false;

    function render(focusValue) {
        const group = filter?.value;
        const options = [...select.options].filter(o => o.value !== '0'
            && (!filter || o.selected || (group !== '0' && (o.dataset.group === group || !o.dataset.group))));
        box.replaceChildren();

        if (filter && group === '0' && options.length === 0) {
            box.append(element('span', 'text-muted', 'Primero elige para quién es.'));
            return;
        }

        const chips = [];
        options.forEach((option, i) => {
            // Ya elegido para quien es, no se repite "de caballero" en cada prenda
            const who = label === 'tipo' && filter?.value !== '0' ? filter?.selectedOptions[0]?.text.replace(/s$/, '') : null;
            const chip = element('button', 'chip', who ? option.text.replace(new RegExp(' (de|para) ' + who + 's?$', 'i'), '') : option.text);
            if (label === 'tipo' || label === 'departamento') chip.prepend(garmentIcon(option.text));
            chip.setAttribute('aria-pressed', option.selected);
            chip.hidden = !showAll && i >= VISIBLE && !option.selected;
            chip.onclick = () => {
                select.value = option.value;
                select.dispatchEvent(new Event('change'));
                render(option.value);
            };
            chips.push(chip);
            box.append(chip);
            if (option.value === focusValue) chip.focus();
        });

        if (showAll && options.length > VISIBLE) {
            const search = element('input', 'form-control');
            search.type = 'search';
            search.placeholder = 'Escribe para encontrar';
            search.setAttribute('aria-label', 'Buscar ' + label);
            search.oninput = () => chips.forEach(c => c.hidden = !plain(c.textContent).includes(plain(search.value)));
            search.onkeydown = event => { if (event.key === 'Enter') event.preventDefault(); };
            box.prepend(search);
        } else if (chips.some(c => c.hidden)) {
            const more = element('button', 'chip nuevo', 'Ver todas (' + options.length + ')');
            more.onclick = () => { showAll = true; render(); };
            box.append(more);
        }

        if (select.dataset.url) {
            const add = element('button', 'chip nuevo', '+ Nuevo');
            add.setAttribute('aria-label', 'Agregar ' + label);
            add.onclick = () => ask(add);
            box.append(add);
        }
    }

    // Tambien se repinta si el valor lo cambia el atajo de dictado
    select.addEventListener('change', () => render());

    filter?.addEventListener('change', () => {
        const chosen = select.selectedOptions[0];
        if (chosen?.dataset.group && chosen.dataset.group !== filter.value) select.value = '0';
        showAll = false;
        render();
    });

    // Campo en linea para el nombre nuevo (Enter guarda, Escape cancela)
    function ask(addButton) {
        const row = element('div', 'input-group');
        const input = element('input', 'form-control');
        input.maxLength = 100;
        input.dataset.text = label === 'marca' ? 'nombre' : 'frase';
        input.placeholder = 'Nombre de ' + label;
        input.setAttribute('aria-label', input.placeholder);
        const save = element('button', 'btn btn-primary', 'Guardar');
        const error = element('div', 'text-danger w-100');
        error.setAttribute('role', 'alert');
        if (label === 'tipo' && !document.getElementById('prendas')) {
            const list = element('datalist', '');
            list.id = 'prendas';
            GARMENTS.forEach(g => list.append(new Option(g)));
            document.body.append(list);
        }
        if (label === 'tipo') input.setAttribute('list', 'prendas');

        async function send() {
            const name = formatText(input.value, input.dataset.text);
            if (!name || save.disabled) return;
            save.disabled = true;
            const body = new FormData();
            body.append('name', name);
            if (filter) body.append('departmentId', filter.value);
            body.append('__RequestVerificationToken', select.form.querySelector('[name="__RequestVerificationToken"]').value);
            try {
                const response = await fetch(select.dataset.url, { method: 'POST', body });
                if (!response.ok) {
                    throw new Error(response.status === 400 ? await response.text() : 'No se pudo guardar. Recarga la página.');
                }
                const item = await response.json();
                if (![...select.options].some(o => o.value == item.id)) {
                    const option = new Option(item.name, item.id);
                    if (filter && filter.value !== '0') option.dataset.group = filter.value;
                    select.add(option);
                }
                select.value = item.id;
                select.dispatchEvent(new Event('change'));
                render(String(item.id));
            } catch (problem) {
                error.textContent = problem.message;
                save.disabled = false;
            }
        }

        save.onclick = send;
        input.onkeydown = event => {
            if (event.key === 'Enter') { event.preventDefault(); send(); }
            if (event.key === 'Escape') render();
        };
        row.append(input, save, error);
        addButton.replaceWith(row);
        input.focus();
    }

    render();
});

// Botones - y + junto a una cantidad (tambien los que se crean despues)
document.addEventListener('click', event => {
    const button = event.target.closest('.paso button[data-paso]');
    if (!button) return;
    const input = button.closest('.paso').querySelector('input');
    input.value = Math.max(0, (Number(input.value) || 0) + Number(button.dataset.paso));
    input.dispatchEvent(new Event('input', { bubbles: true }));
});

// Buscar cliente: muestra el elegido y los primeros que coinciden
document.querySelectorAll('[data-clientes]').forEach(box => {
    const search = box.querySelector('[data-buscar]');
    if (!search) return;
    const radios = [...box.querySelectorAll('input[name="customerId"]')];
    const vales = box.querySelector('[data-vales]');
    const none = box.querySelector('[data-ninguno]');
    const show = () => {
        const words = plain(search.value.trim());
        const onlyVouchers = vales.getAttribute('aria-pressed') === 'true';
        let shown = 0;
        radios.forEach(radio => {
            const label = radio.nextElementSibling;
            const match = (words || onlyVouchers)
                && plain(label.textContent).includes(words)
                && (!onlyVouchers || Number(radio.dataset.balance) > 0);
            label.hidden = !match && !radio.checked;
            if (match) shown++;
        });
        none.hidden = shown > 0 || (!words && !onlyVouchers);
    };
    search.addEventListener('input', show);
    vales.addEventListener('click', () => {
        vales.setAttribute('aria-pressed', vales.getAttribute('aria-pressed') !== 'true');
        show();
    });
    search.addEventListener('keydown', event => { if (event.key === 'Enter') event.preventDefault(); });
    // Elegir un cliente borra los datos del nuevo, y al reves
    const fields = [...box.querySelectorAll('details input')];
    box.addEventListener('input', event => {
        if (fields.includes(event.target)) { radios.forEach(r => r.checked = false); show(); }
    });
    box.addEventListener('change', event => {
        if (radios.includes(event.target)) fields.forEach(f => f.value = '');
    });
    show();
});

// Filtro simple de una lista
document.querySelectorAll('[data-filtra]').forEach(search => search.addEventListener('input', () => {
    document.querySelectorAll(search.dataset.filtra + ' .renglon').forEach(row =>
        row.style.display = plain(row.textContent).includes(plain(search.value)) ? '' : 'none');
}));

// Cuanto queda en efectivo al cobrar
document.querySelectorAll('form[data-cobro]').forEach(form => {
    const out = form.querySelector('[data-efectivo]');
    const value = name => Number(form.elements[name]?.value) || 0;
    if (!out) return;
    const change = form.querySelector('[data-cambio]');
    const received = form.elements.received;
    const cash = () => Math.round((Number(form.dataset.cobro) - value('discount') - value('card') - value('transfer') - value('voucher')) * 100) / 100;
    const money = amount => '$' + amount.toLocaleString('en-US');

    // El vale del cliente elegido (o el de la venta, en un cambio) se aplica solo, hasta donde alcance
    const box = form.querySelector('[data-vale]');
    const voucher = form.elements.voucher;
    let customer = '', use = true, typed = false;
    const applyVoucher = () => {
        // En la venta puede haber varios clientes marcados: sus vales se suman
        const chosen = [...form.querySelectorAll('input[name="customerId"]:checked')];
        const balance = chosen.length
            ? Math.round(chosen.reduce((sum, c) => sum + Number(c.dataset.balance), 0) * 100) / 100
            : Number(form.dataset.vale) || 0;
        const who = chosen.map(c => c.value).join(',');
        if (who !== customer) {
            customer = who;
            use = true;
            typed = false;
            voucher.value = '';
        }
        if (balance > 0 && !typed) {
            const rest = cash() + value('voucher');
            const used = use ? Math.max(0, Math.min(balance, Math.round(rest * 100) / 100)) : 0;
            voucher.value = used || '';
        }
        box.hidden = balance <= 0;
        box.querySelector('span').textContent = use
            ? 'Vale de ' + money(balance) + ': se usan ' + money(value('voucher'))
            : 'Tiene ' + money(balance) + ' de vale, sin usar';
        box.querySelector('button').textContent = use ? 'No usar vale' : 'Usar vale';
    };
    const update = () => {
        applyVoucher();
        const due = cash();
        out.textContent = due < 0 ? 'sobra ' + money(-due) : money(due);
        const back = Math.round((value('received') - due) * 100) / 100;
        change.textContent = value('received') <= 0 || due < 0 ? '' : back < 0 ? 'Faltan ' + money(-back) : 'Cambio: ' + money(back);
        change.classList.toggle('text-danger', back < 0);
    };
    form.addEventListener('input', event => {
        if (event.target === voucher) { typed = true; use = true; }
        update();
    });
    box.querySelector('button').addEventListener('click', () => {
        use = !use;
        typed = false;
        voucher.value = '';
        update();
    });
    form.querySelectorAll('[data-billete]').forEach(button => button.addEventListener('click', () => {
        const bill = button.dataset.billete;
        // Cada billete se suma a lo anterior: 100 y 50 son 150
        received.value = bill === 'exacto' ? Math.max(0, cash()) : bill === 'borrar' ? '' : value('received') + Number(bill);
        update();
    }));
    update();
});

document.querySelectorAll('[data-poner]').forEach(button => button.addEventListener('click', () => {
    document.getElementById(button.dataset.en).value = button.dataset.poner;
}));

// Ventana con la hojita del apartado. Va colgada del body para que al imprimir salga sola
document.querySelectorAll('.ventana').forEach(popup => {
    document.body.append(popup);
    const close = () => popup.hidden = true;
    popup.querySelector('[data-cerrar]').addEventListener('click', close);
    popup.addEventListener('click', event => { if (event.target === popup) close(); });
    document.addEventListener('keydown', event => { if (event.key === 'Escape') close(); });
    document.querySelectorAll('[data-ver="' + popup.id + '"]').forEach(button => button.addEventListener('click', () => popup.hidden = false));
    if (!popup.hidden) (popup.querySelector('[data-imprimir]') ?? popup.querySelector('[data-cerrar]')).focus();
});

// Aviso de cierre: sale a su hora (o al abrir una pantalla despues) y una sola vez al dia
document.querySelectorAll('[data-en-ms]').forEach(popup => {
    const key = 'cierre-' + popup.dataset.dia;
    if (sessionStorage.getItem(key)) return;
    setTimeout(() => {
        popup.hidden = false;
        sessionStorage.setItem(key, '1');
    }, Math.max(0, Number(popup.dataset.enMs)));
});

document.querySelectorAll('[data-imprimir]').forEach(button => button.addEventListener('click', () => window.print()));

// Si la prenda salio mala no se le pide tener bien el cierre y los botones
document.querySelectorAll('[data-mala]').forEach(check => check.addEventListener('change', () => {
    const other = document.getElementById(check.dataset.mala);
    other.disabled = check.checked;
    if (check.checked) other.checked = false;
    // y aparece la contrasena de quien autoriza (si hace falta)
    document.querySelectorAll('[data-si="' + check.id + '"]').forEach(box => box.hidden = box.disabled = !check.checked);
}));

// Evita guardar dos veces con doble toque
document.addEventListener('submit', event => {
    const form = event.target;
    if (form.method !== 'post' || event.defaultPrevented) return;
    if (form.dataset.enviado) event.preventDefault();
    form.dataset.enviado = '1';
});

// Pedido: solo las tallas de la prenda elegida; si la prenda no tiene ninguna, salen todas
document.querySelectorAll('[data-tallas]').forEach(box => {
    const select = document.getElementById(box.dataset.tallas);
    const hint = box.querySelector('[data-pista]');
    const boxes = [...box.querySelectorAll('input[type="checkbox"]')];
    const show = () => {
        const chosen = select.value !== '0';
        const usual = (select.selectedOptions[0]?.dataset.sizes || '').split('|').filter(Boolean);
        boxes.forEach(input => {
            const fits = chosen && (usual.length === 0 || usual.includes(input.value));
            if (!fits) input.checked = false;
            input.nextElementSibling.hidden = !fits;
        });
        hint.hidden = chosen;
    };
    select.addEventListener('change', show);
    show();
});

// El color se pone tambien desde aqui, por si el navegador ignora el estilo escrito en la pagina
document.querySelectorAll('.circulo[style], .punto[style]').forEach(dot => {
    const color = dot.getAttribute('style').split('--color:')[1];
    if (color) dot.style.background = color.replace(/;\s*$/, '');
});

// Los botones que quitan o entregan algo preguntan antes
document.addEventListener('submit', event => {
    const question = event.target.dataset.confirm;
    if (question && !window.confirm(question)) {
        event.preventDefault();
        event.stopImmediatePropagation();
    }
}, true);
