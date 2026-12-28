// Entiende frases como "chamarra de caballero Nike costo 200, negras 98 110" para llenar la captura.
// Todo pasa en el navegador y no guarda nada: la persona revisa y toca el boton.
(function (root) {
    const plain = text => text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();
    // "negras", "negro" y "negra" quedan igual; se aplica a lo dicho y a la lista de colores
    const stem = word => word.replace(/([aeiou][ls])es$/, '$1').replace(/s$/, '').replace(/a$/, 'o');

    const NUMBERS = ['cero', 'uno', 'dos', 'tres', 'cuatro', 'cinco', 'seis', 'siete', 'ocho', 'nueve', 'diez',
        'once', 'doce', 'trece', 'catorce', 'quince', 'dieciseis', 'diecisiete', 'dieciocho', 'diecinueve', 'veinte'];
    const WORDS = Object.fromEntries(NUMBERS.map((word, i) => [word, i]));
    Object.assign(WORDS, { un: 1, una: 1, treinta: 30, cuarenta: 40 });

    // Palabras que se dicen y no cambian nada
    const FILLERS = new Set(['y', 'de', 'del', 'en', 'color', 'etiqueta', 'etiquetas', 'codigo', 'codigos', 'numero', 'numeros',
        'job', 'la', 'el', 'las', 'los', 'son', 'le', 'puse', 'para', 'marca', 'con', 'tambien', 'mas', 'luego']);
    const RANGE = new Set(['al', 'a', 'hasta']);

    const matches = (words, at, phrase) => phrase.every((part, i) => words[at + i] !== undefined && stem(words[at + i]) === part);
    // "120-122" se lee igual que "120 al 122"
    const spoken = text => plain(text).replace(/(\d)\s*-\s*(?=\d)/g, '$1 al ');

    // "98, 101 110-112". Regresa null si algo no es un numero
    function readCodes(text) {
        const codes = [];
        const words = spoken(text).split(/[^a-z0-9]+/).filter(Boolean);
        for (let i = 0; i < words.length; i++) {
            const number = words[i].replace(/^job0*/, '');
            if (RANGE.has(words[i]) && codes.length && /^\d+$/.test(words[i + 1] ?? '')) {
                const last = Number(words[++i]);
                const first = codes[codes.length - 1];
                if (last < first || last - first >= 200) return null;
                for (let n = first + 1; n <= last; n++) codes.push(n);
            } else if (words[i] === 'job') continue;
            else if (/^\d+$/.test(number) && Number(number) > 0) codes.push(Number(number));
            else return null;
        }
        return codes;
    }

    // Regresa { items: [{ color, codes }], problems: [texto] }
    function readDictation(text, colors, onlyColor) {
        const words = spoken(text).split(/[^a-z0-9]+/).filter(Boolean);
        const known = colors.map(name => [plain(name).split(' ').map(stem), name]).sort((a, b) => b[0].length - a[0].length);
        const found = [];
        const problems = [];

        for (let i = 0; i < words.length;) {
            const word = words[i];
            const color = known.find(([phrase]) => matches(words, i, phrase));
            const number = /^\d+$/.test(word) ? Number(word) : WORDS[word];
            const last = found[found.length - 1];

            if (color) {
                found.push({ color: color[1] });
                i += color[0].length;
                continue;
            }
            if (RANGE.has(word) && last?.code !== undefined && /^\d+$/.test(words[i + 1] ?? '')) {
                const end = Number(words[i + 1]);
                if (end >= last.code && end - last.code < 200)
                    for (let n = last.code + 1; n <= end; n++) found.push({ code: n });
                else problems.push('No entendí de ' + last.code + ' a ' + end + '.');
                i += 2;
                continue;
            }
            if (number > 0) found.push({ code: number });
            else if (!FILLERS.has(word)) problems.push('No entendí "' + word + '".');
            i++;
        }

        // Si el color se dice primero vale para los numeros que siguen; si no, para los de atras
        const leading = found[0]?.color !== undefined;
        const said = [];
        let color = null;
        for (const token of found) {
            if (token.color === undefined) said.push({ code: token.code, color: leading ? color : null });
            else {
                color = token.color;
                if (!leading) said.filter(item => !item.color).forEach(item => item.color = token.color);
            }
        }

        const items = [];
        const seen = new Set();
        const loose = [];
        for (const item of said) {
            item.color ??= onlyColor ?? null;
            if (seen.has(item.code)) problems.push('Repetiste el ' + item.code + '.');
            else if (!item.color) loose.push(item.code);
            else {
                const same = items.find(i => i.color === item.color);
                if (same) same.codes.push(item.code);
                else items.push({ color: item.color, codes: [item.code] });
            }
            seen.add(item.code);
        }
        if (loose.length) problems.push('Faltó el color de ' + loose.join(', ') + '.');
        return { items, problems };
    }

    // Sin tocar la "a" final: "niños" y "niñas" son distintos
    const one = word => word.replace(/([nlr])es$/, '$1').replace(/s$/, '');
    const split = text => plain(text).split(/[^a-z0-9]+/).filter(Boolean).map(one);
    const OTHER_NAMES = { caballero: ['hombre'], dama: ['mujer'] };

    // Quita la primera vez que aparece la frase y dice si estaba
    function take(words, phrase) {
        const at = words.findIndex((w, i) => phrase.every((part, j) => words[i + j] !== undefined && one(words[i + j]) === part));
        if (at >= 0 && phrase.length) words.splice(at, phrase.length);
        return at >= 0 && phrase.length > 0;
    }

    // "Chamarra de caballero" se dice tambien "chamarra ... caballero"
    function garment(name, department) {
        const words = split(name);
        const tail = department ? split(department)[0] : null;
        if (tail && words.length > 1 && words[words.length - 1] === tail) {
            words.pop();
            if (words[words.length - 1] === 'de') words.pop();
        }
        return words;
    }

    // Regresa { departmentId, typeId, brandId, cost, rest, problems }
    function readProduct(text, catalog) {
        let clean = plain(text);
        let cost = null;
        clean = clean.replace(/(?:(?:costo|cuesta|cuestan|costaron)(?: de)? \$? ?(\d+(?:\.\d+)?)(?: pesos)?|\ba \$? ?(\d+(?:\.\d+)?) pesos)/, (all, a, b) => {
            cost = a ?? b;
            return ' ';
        });
        const words = spoken(clean).split(/[^a-z0-9]+/).filter(Boolean);

        const names = d => [split(d.name)[0], ...(OTHER_NAMES[split(d.name)[0]] ?? [])];
        const departments = catalog.departments.filter(d => names(d).some(n => words.map(one).includes(n)));
        const department = departments.length === 1 ? departments[0] : null;

        const candidates = catalog.types
            .filter(t => !department || t.department === department.id)
            .map(t => ({ type: t, words: garment(t.name, catalog.departments.find(d => d.id === t.department)?.name) }))
            .filter(c => take([...words], c.words))
            .sort((a, b) => b.words.length - a.words.length);
        const best = candidates.filter(c => c.words.length === candidates[0].words.length);
        const problems = [];
        let type = null;
        if (best.length === 1) type = best[0].type;
        else if (best.length > 1) problems.push('Di para quién es la prenda.');
        if (candidates.length) take(words, candidates[0].words);
        if (department) for (const name of names(department)) take(words, [name]);

        const brand = [...catalog.brands]
            .sort((a, b) => split(b.name).length - split(a.name).length)
            .find(b => take(words, split(b.name)));

        return {
            departmentId: department?.id ?? type?.department ?? null,
            typeId: type?.id ?? null,
            brandId: brand?.id ?? null,
            cost,
            rest: words.join(' '),
            problems
        };
    }

    if (typeof module !== 'undefined') module.exports = { readDictation, readProduct, readCodes };
    else Object.assign(root, { readDictation, readProduct, readCodes });
})(this);
