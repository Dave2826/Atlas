// Frases como las diria quien captura la ropa que llega. Correr: node --test tests/js/dictation.test.js
const test = require('node:test');
const assert = require('node:assert');
const { readDictation } = require('../../Atlas/wwwroot/js/dictation.js');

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
