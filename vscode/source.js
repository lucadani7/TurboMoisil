// @ts-check
'use strict';

// What the extension finds in the text of a program by itself, without the moisil program.
// It also works while a line is being typed, when the program is not correct yet.

// A summary can have several lines. In stack<summary>, where summary is a class, the same signs mean something else.
const TEXTS = /(?<![\p{L}0-9_])<summary>(?:(?!<\/summary>)[^])*(?:<\/summary>)?|\/\/.*|"(?:\\.|[^"\\\n])*"?/gu;
const WORD = /[\p{L}_][\p{L}0-9_]*/gu;
const OPENING = '([{';
const CLOSING = ')]}';

/** Replaces comments and strings with spaces, so that everything else keeps its place. @param {string} text */
const withoutTexts = text => text.replace(TEXTS, found => ' '.repeat(found.length));

/** Whether a program cut at the cursor ends inside a comment or a string. @param {string} before */
function isInsideText(before) {
    const last = [...before.matchAll(TEXTS)].at(-1);
    if (!last || last.index + last[0].length < before.length) return false;
    if (last[0].startsWith('<')) return !last[0].endsWith('</summary>');
    return last[0].startsWith('//') || !/^"(?:\\.|[^"\\])*"$/.test(last[0]);
}

/** The functions written in a program: name -> signature. @param {string} text @returns {Map<string, string>} */
function functionsIn(text) {
    const declarations = withoutTexts(text).matchAll(/\bfunction\s+([\p{L}_][\p{L}0-9_]*)\s*(\([^()]*\))\s*:\s*([^{}\n;]*)/gu);
    return new Map([...declarations].map(([, name, parameters, result]) =>
        [name, `${name}${parameters.replace(/\s+/g, ' ')}: ${result.trim()}`]));
}

/** What the summaries above the functions of a program say: name -> text. @param {string} text @returns {Map<string, string>} */
function summariesIn(text) {
    const summaries = new Map();
    for (const { 0: found, index } of text.matchAll(TEXTS)) {
        if (!found.startsWith('<') || !found.endsWith('</summary>')) continue;
        const name = /^\s*function\s+([\p{L}_][\p{L}0-9_]*)/u.exec(withoutTexts(text.slice(index + found.length)))?.[1];
        const lines = found.slice('<summary>'.length, -'</summary>'.length).split('\n').map(line => line.trim());
        if (name) summaries.set(name, lines.join('\n').trim());
    }
    return summaries;
}

/** The words of a program and how many times each appears. @param {string} text @returns {Map<string, number>} */
function wordsIn(text) {
    const counts = new Map();
    for (const [word] of withoutTexts(text).matchAll(WORD)) counts.set(word, (counts.get(word) ?? 0) + 1);
    return counts;
}

/**
 * The call around the cursor and the number of the argument, starting from 0.
 * @param {string} before the program up to the cursor
 * @returns {{ name: string, argument: number } | undefined}
 */
function findCall(before) {
    if (isInsideText(before)) before = before.slice(0, [...before.matchAll(TEXTS)].at(-1)?.index);
    const code = withoutTexts(before);
    let depth = 0;
    let argument = 0;
    for (let i = code.length - 1; i >= 0; i--) {
        const c = code[i];
        if (CLOSING.includes(c)) {
            depth++;
        } else if (depth > 0) {
            if (OPENING.includes(c)) depth--;
        } else if (c === ',') {
            argument++;
        } else if (c === ';' || c === '{') {
            return undefined;
        } else if (c === '[') {
            argument = 0; // a list: its commas do not separate arguments
        } else if (c === '(') {
            const found = /(\bfunction\s+)?([\p{L}_][\p{L}0-9_]*)\s*$/u.exec(code.slice(0, i));
            if (found) return found[1] ? undefined : { name: found[2], argument };
            argument = 0; // simple parentheses
        }
    }
    return undefined;
}

/**
 * The forms of a function, because some signatures describe two: "f(a): int, or f(a, b): expr".
 * Each has the places of its parameters in the label.
 * @param {string} name @param {string} signature
 * @returns {{ label: string, parameters: [number, number][] }[]}
 */
function formsOf(name, signature) {
    return signature.split(new RegExp(`(?:, or |; for several pieces: )(?=${name}\\()`, 'u')).map(label => ({ label, parameters: parametersOf(label) }));
}

/** @param {string} label @returns {[number, number][]} */
function parametersOf(label) {
    /** @type {[number, number][]} */
    const places = [];
    let depth = 0;
    let start = label.indexOf('(') + 1;
    for (let i = start; i < label.length; i++) {
        const c = label[i];
        const isEnd = c === ')' && depth === 0;
        if (isEnd || c === ',' && depth === 0) {
            while (label[start] === ' ') start++;
            if (i > start) places.push([start, i]);
            start = i + 1;
            if (isEnd) break;
        } else if ('([<'.includes(c)) {
            depth++;
        } else if (')]>'.includes(c)) {
            depth--;
        }
    }
    return places;
}

/**
 * Whether a release is newer than what moisil --version printed. A program built from the source code has no number, and is left alone.
 * @param {string} latest like 0.5.0 @param {string} installed like "Turbo Moisil 0.4.0", or empty for a program too old to tell
 */
function isNewer(latest, installed) {
    if (!/^\d+(\.\d+)+$/.test(latest)) return false;
    if (installed === '') return true;
    const version = /\d+(\.\d+)+/.exec(installed.replace(/\(.*\)/, ''))?.[0];
    if (!version) return false;
    const [a, b] = [latest, version].map(text => text.split('.').map(Number));
    for (let i = 0; i < Math.max(a.length, b.length); i++) {
        if ((a[i] ?? 0) !== (b[i] ?? 0)) return (a[i] ?? 0) > (b[i] ?? 0);
    }
    return false;
}

module.exports = { isInsideText, isNewer, functionsIn, summariesIn, wordsIn, findCall, formsOf };
