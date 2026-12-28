// Frases como las diria quien captura la ropa que llega. Correr: node --test tests/js/dictation.test.js
const test = require('node:test');
const assert = require('node:assert');
const { readDictation, readProduct } = require('../../Atlas/wwwroot/js/dictation.js');

const colors = ['Negro', 'Blanco', 'Azul', 'Azul marino', 'Azul cielo', 'Rojo', 'Rosa', 'Palo de rosa', 'Gris', 'Café'];
const letters = ['XCH', 'CH', 'M', 'G', 'XG', 'XXG'];
const waist = ['28', '30', '32', '34', '36'];
const months = ['0-3 m', '3-6 m', '6-9 m'];

const read = (text, sizes = letters) =>
    readDictation(text, sizes, colors).items.map(i => `${i.qty} ${i.size} ${i.color}`);
const problems = (text, sizes = letters) => readDictation(text, sizes, colors).problems;

test('el color despues de cada talla', () => {
    assert.deepStrictEqual(read('2 medianas azul cielo, 1 grande azul marino'), ['2 M Azul cielo', '1 G Azul marino']);
});

test('sin comas y con numeros en palabras, como sale al dictar', () => {
    assert.deepStrictEqual(read('dos medianas azul cielo una grande azul marino'), ['2 M Azul cielo', '1 G Azul marino']);
});

test('un color al final vale para todo lo anterior', () => {
    assert.deepStrictEqual(read('2 medianas y 3 grandes negras'), ['2 M Negro', '3 G Negro']);
});

test('un color al principio vale para todo lo que sigue', () => {
    assert.deepStrictEqual(read('azul 2 chicas 1 grande, rojo 3 medianas'), ['2 CH Azul', '1 G Azul', '3 M Rojo']);
});

test('extra chica, extra grande y doble extra grande', () => {
    assert.deepStrictEqual(read('1 extra chica 2 extra grandes 3 doble extra grandes rosa'), ['1 XCH Rosa', '2 XG Rosa', '3 XXG Rosa']);
});

test('tallas por numero, con o sin la palabra talla', () => {
    assert.deepStrictEqual(read('2 del 32 y una talla 34 gris', waist), ['2 32 Gris', '1 34 Gris']);
    assert.deepStrictEqual(read('tres 30 cafés', waist), ['3 30 Café']);
});

test('tallas de bebe por meses', () => {
    assert.deepStrictEqual(read('dos de 3 a 6 meses blancos', months), ['2 3-6 m Blanco']);
});

test('avisa de una talla que la prenda no tiene y no la agrega', () => {
    assert.deepStrictEqual(read('2 triples extra grandes negro'), []);
    assert.match(problems('2 triples extra grandes negro').join(' '), /XXXG/);
});

test('avisa si falta el color o no entiende una palabra', () => {
    assert.match(problems('2 medianas').join(' '), /color/i);
    assert.match(problems('2 medianas turqeza').join(' '), /turqeza/);
});

test('un solo color ya elegido en pantalla se usa cuando no se dice', () => {
    assert.deepStrictEqual(readDictation('2 medianas', letters, colors, 'Rojo').items, [{ qty: 2, size: 'M', color: 'Rojo' }]);
});

test('la misma talla y color dicha dos veces se suma', () => {
    assert.deepStrictEqual(read('1 mediana negra y otra mediana negra'), ['2 M Negro']);
});

const catalog = {
    departments: [{ id: '1', name: 'Caballero' }, { id: '2', name: 'Dama' }, { id: '3', name: 'Niños' }, { id: '4', name: 'Niñas' }],
    types: [
        { id: '10', department: '1', name: 'Chamarra de caballero' }, { id: '11', department: '2', name: 'Chamarra de dama' },
        { id: '12', department: '1', name: 'Pantalón de vestir de caballero' }, { id: '13', department: '1', name: 'Camisa casual de caballero' },
        { id: '14', department: '2', name: 'Blusa' }, { id: '15', department: '4', name: 'Vestido de niña' }
    ],
    brands: [{ id: '1', name: 'Sin marca' }, { id: '2', name: 'Nike' }, { id: '3', name: "Levi's" }, { id: '4', name: 'American Eagle' }]
};
const product = text => {
    const p = readProduct(text, catalog);
    return [p.typeId, p.brandId, p.cost];
};

test('prenda, para quien, marca y costo', () => {
    assert.deepStrictEqual(product('chamarra de caballero marca Nike costo 200'), ['10', '2', '200']);
    assert.deepStrictEqual(product('para dama chamarras sin marca, cuestan 150 pesos'), ['11', '1', '150']);
    assert.deepStrictEqual(product('pantalones de vestir para hombre American Eagle'), ['12', '4', null]);
    assert.deepStrictEqual(product('vestidos de niñas'), ['15', null, null]);
    assert.deepStrictEqual(product("blusa Levi's a 90 pesos"), ['14', '3', '90']);
});

test('no adivina si la prenda es de varios y no se dijo para quien', () => {
    const p = readProduct('chamarra nike', catalog);
    assert.strictEqual(p.typeId, null);
    assert.match(p.problems.join(' '), /para quién/);
});

test('lo que sobra son los colores y las cantidades', () => {
    const p = readProduct('chamarra de caballero Nike costo 200, 2 medianas negras y una grande azul marino', catalog);
    assert.deepStrictEqual(readDictation(p.rest, letters, colors).items.map(i => `${i.qty} ${i.size} ${i.color}`), ['2 M Negro', '1 G Azul marino']);
});
