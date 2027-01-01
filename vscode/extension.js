// @ts-check
'use strict';

const vscode = require('vscode');
const { execFile } = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { formsOf, functionsIn, summariesIn, wordsIn, isInsideText, findCall, isNewer } = require('./source');

const LANGUAGE = 'moi';
const TASK_SOURCE = 'Turbo Moisil';
const RELEASES = 'https://github.com/lucadani7/TurboMoisil/releases';
const LATEST_RELEASE = 'https://api.github.com/repos/lucadani7/TurboMoisil/releases/latest';
const DAY = 24 * 60 * 60 * 1000;
const DOWNLOAD = 'Download';
const OPEN_SETTINGS = 'Open Settings';
const CHECK_DELAY = 300; // milliseconds after the last key
const CHECK_TIMEOUT = 10000;
const MAX_OUTPUT = 16 * 1024 * 1024;
const KEYWORDS = [
    'var', 'const', 'function', 'int', 'rational', 'double', 'complex', 'expr', 'bool', 'bitset', 'graph', 'point',
    'string', 'symbol', 'void', 'if', 'else', 'while', 'do', 'for', 'in', 'break', 'continue', 'switch', 'case', 'default', 'return',
    'swap', 'open', 'final', 'class', 'search', 'success', 'failure', 'true', 'false', 'null'
];

/**
 * The built-in functions. An older moisil gives only the signatures.
 * @typedef {{ name: string, signature: string, description?: string, example?: string, result?: string }} FunctionInfo
 * @type {Map<string, FunctionInfo>}
 */
let builtins = new Map();
/** Which moisil gave them. After install.sh, it is another one. */
let builtinsSource = '';
let hasWarned = false;

/** @param {vscode.ExtensionContext} context */
function activate(context) {
    const problems = vscode.languages.createDiagnosticCollection(LANGUAGE);
    /** @type {Map<string, NodeJS.Timeout>} */
    const timers = new Map();

    /** @param {vscode.TextDocument} document @param {number} delay */
    const checkLater = (document, delay) => {
        if (document.languageId !== LANGUAGE) return;
        const key = document.uri.toString();
        clearTimeout(timers.get(key));
        timers.set(key, setTimeout(() => {
            timers.delete(key);
            check(document, problems);
        }, delay));
    };
    const start = () => {
        const program = findProgram();
        if (program) refreshFunctions(program);
        for (const document of vscode.workspace.textDocuments) checkLater(document, 0);
    };

    context.subscriptions.push(
        problems,
        vscode.commands.registerCommand('turboMoisil.run', run),
        vscode.workspace.onDidOpenTextDocument(document => checkLater(document, 0)),
        vscode.workspace.onDidChangeTextDocument(event => checkLater(event.document, CHECK_DELAY)),
        vscode.workspace.onDidCloseTextDocument(document => {
            const key = document.uri.toString();
            clearTimeout(timers.get(key));
            timers.delete(key);
            problems.delete(document.uri);
        }),
        // Coming back from a terminal, where moisil may have been installed again
        vscode.window.onDidChangeWindowState(state => {
            if (state.focused) start();
        }),
        vscode.workspace.onDidChangeConfiguration(event => {
            if (!event.affectsConfiguration('turboMoisil.path')) return;
            hasWarned = false;
            start();
        }),
        vscode.languages.registerCompletionItemProvider(LANGUAGE, { provideCompletionItems }),
        vscode.languages.registerSignatureHelpProvider(LANGUAGE, { provideSignatureHelp }, '(', ','),
        vscode.languages.registerHoverProvider(LANGUAGE, { provideHover })
    );
    start();
    checkForUpdate(context.globalState);
}

/** The path of the moisil program, or undefined after telling the user that it is missing. */
function findProgram() {
    const chosen = vscode.workspace.getConfiguration('turboMoisil').get('path', '').trim();
    const isWindows = process.platform === 'win32';
    const name = isWindows ? 'moisil.exe' : 'moisil';
    // The place used by install.sh and install.ps1
    const installed = isWindows
        ? path.join(process.env.LOCALAPPDATA ?? path.join(os.homedir(), 'AppData', 'Local'), 'Programs', 'TurboMoisil')
        : path.join(os.homedir(), '.local', 'bin');
    const folders = (process.env.PATH ?? '').split(path.delimiter).filter(folder => path.isAbsolute(folder));
    const candidates = chosen ? [chosen] : [...folders, installed].map(folder => path.join(folder, name));
    const found = candidates.find(isProgram);
    if (!found) warnMissing(chosen);
    return found;
}

/** @param {string} file */
function isProgram(file) {
    try {
        fs.accessSync(file, fs.constants.X_OK);
        return fs.statSync(file).isFile();
    } catch {
        return false;
    }
}

/** @param {string} chosen */
async function warnMissing(chosen) {
    if (hasWarned) return;
    hasWarned = true;
    const message = chosen
        ? `There is no program at ${chosen}. Check the setting turboMoisil.path.`
        : 'The extension needs the program moisil, which was not found. Download it, or give its path in the settings.';
    const answer = await vscode.window.showWarningMessage(message, ...(chosen ? [] : [DOWNLOAD]), OPEN_SETTINGS);
    if (answer === DOWNLOAD) {
        await vscode.env.openExternal(vscode.Uri.parse(RELEASES));
    } else if (answer === OPEN_SETTINGS) {
        await vscode.commands.executeCommand('workbench.action.openSettings', 'turboMoisil.path');
    }
}

/** Reads the list of functions again, but only if the program has changed. @param {string} program */
function refreshFunctions(program) {
    const time = fs.statSync(program, { throwIfNoEntry: false })?.mtimeMs;
    const source = `${program} ${time}`;
    if (source === builtinsSource) return;
    execFile(program, ['--functions'], { timeout: CHECK_TIMEOUT, maxBuffer: MAX_OUTPUT }, (error, output) => {
        if (error) return showFailure(error);
        builtinsSource = source;
        builtins = new Map(JSON.parse(output).map((/** @type {FunctionInfo} */ f) => [f.name, f]));
    });
}

/** @param {vscode.TextDocument} document @param {vscode.DiagnosticCollection} problems */
function check(document, problems) {
    const program = document.isClosed ? undefined : findProgram();
    if (!program) return;
    refreshFunctions(program);
    const version = document.version;
    const child = execFile(program, ['--check'], { timeout: CHECK_TIMEOUT }, (error, output) => {
        if (document.isClosed || document.version !== version) return; // a newer check follows
        if (error) return showFailure(error);
        hasWarned = false;
        problems.set(document.uri, JSON.parse(output).map((/** @type {{ line: number, column: number, message: string, isWarning?: boolean }} */ problem) => {
            const range = rangeOf(document, new vscode.Position(problem.line - 1, problem.column - 1));
            const diagnostic = new vscode.Diagnostic(range, problem.message, problem.isWarning ? vscode.DiagnosticSeverity.Warning : vscode.DiagnosticSeverity.Error);
            diagnostic.source = TASK_SOURCE;
            return diagnostic;
        }));
    });
    child.stdin?.on('error', () => { }); // the program stopped early, and the callback reports it
    child.stdin?.end(document.getText());
}

/** @param {Error} error */
function showFailure(error) {
    if (hasWarned) return;
    hasWarned = true;
    vscode.window.showErrorMessage(`Turbo Moisil could not check the program: ${error.message}`);
}

/** The word at a position, or one character. At the end of a line, the character before. @param {vscode.TextDocument} document @param {vscode.Position} position */
function rangeOf(document, position) {
    const start = document.validatePosition(position);
    const word = document.getWordRangeAtPosition(start);
    if (word) return word;
    return start.character < document.lineAt(start.line).text.length || start.character === 0
        ? new vscode.Range(start, start.translate(0, 1))
        : new vscode.Range(start.translate(0, -1), start);
}

async function run() {
    const document = vscode.window.activeTextEditor?.document;
    if (document?.languageId !== LANGUAGE) return;
    if ((document.isDirty || document.isUntitled) && !await document.save()) return;
    // A new file gets its name only when it is saved, and then it is another document
    const file = document.isUntitled ? vscode.window.activeTextEditor?.document.uri.fsPath : document.uri.fsPath;
    hasWarned = false;
    const program = findProgram();
    if (!program || !file) return;

    for (const execution of vscode.tasks.taskExecutions) {
        if (execution.task.source === TASK_SOURCE) execution.terminate();
    }
    const task = new vscode.Task(
        { type: 'process' },
        vscode.workspace.getWorkspaceFolder(vscode.Uri.file(file)) ?? vscode.TaskScope.Global,
        path.basename(file),
        TASK_SOURCE,
        new vscode.ProcessExecution(program, [file], { cwd: path.dirname(file) }),
        []);
    task.presentationOptions = { reveal: vscode.TaskRevealKind.Always, clear: true, showReuseMessage: false };
    await vscode.tasks.executeTask(task);
}

/** The signatures that can be used here. The functions of the program hide the built-in ones. @param {vscode.TextDocument} document */
const signaturesFor = document => new Map([...[...builtins.values()].map(f => /** @type {[string, string]} */ ([f.name, f.signature])), ...functionsIn(document.getText())]);

/** @param {vscode.TextDocument} document @param {vscode.Position} position */
const textBefore = (document, position) => document.getText(new vscode.Range(new vscode.Position(0, 0), position));

/** @param {vscode.TextDocument} document @param {vscode.Position} position */
function provideCompletionItems(document, position) {
    if (isInsideText(textBefore(document, position))) return [];
    const word = document.getWordRangeAtPosition(position);
    const next = document.lineAt(position.line).text[(word?.end ?? position).character];
    const signatures = signaturesFor(document);
    const summaries = summariesIn(document.getText());

    const functions = [...signatures].map(([name, signature]) => {
        const item = new vscode.CompletionItem(name, vscode.CompletionItemKind.Function);
        item.detail = signature;
        const description = summaries.get(name) ?? helpFor(name, signature)?.description;
        if (description) item.documentation = description;
        if (next === '(') return item;
        const isWithoutArguments = signature.startsWith(`${name}()`);
        item.insertText = new vscode.SnippetString(isWithoutArguments ? `${name}()` : `${name}($0)`);
        if (!isWithoutArguments) item.command = { command: 'editor.action.triggerParameterHints', title: 'Show parameters' };
        return item;
    });
    const keywords = KEYWORDS
        .filter(keyword => !signatures.has(keyword))
        .map(keyword => new vscode.CompletionItem(keyword, vscode.CompletionItemKind.Keyword));

    // The word being typed is not a suggestion, unless it also appears somewhere else
    const words = wordsIn(document.getText());
    const typed = word ? document.getText(word) : '';
    const names = [...words]
        .filter(([name, count]) => !signatures.has(name) && !KEYWORDS.includes(name) && (name !== typed || count > 1))
        .map(([name]) => new vscode.CompletionItem(name, vscode.CompletionItemKind.Variable));
    return [...functions, ...keywords, ...names];
}

/** @param {vscode.TextDocument} document @param {vscode.Position} position */
function provideSignatureHelp(document, position) {
    const call = findCall(textBefore(document, position));
    const signature = call && signaturesFor(document).get(call.name);
    if (!call || !signature) return undefined;

    const forms = formsOf(call.name, signature);
    const help = new vscode.SignatureHelp();
    help.signatures = forms.map(form => {
        const information = new vscode.SignatureInformation(form.label);
        information.parameters = form.parameters.map(place => new vscode.ParameterInformation(place));
        return information;
    });
    const fitting = forms.findIndex(form => call.argument < form.parameters.length);
    help.activeSignature = fitting < 0 ? 0 : fitting;
    // In print(values...), each argument belongs to the last parameter
    help.activeParameter = Math.min(call.argument, Math.max(0, forms[help.activeSignature].parameters.length - 1));
    return help;
}

/** @param {vscode.TextDocument} document @param {vscode.Position} position */
function provideHover(document, position) {
    const word = document.getWordRangeAtPosition(position);
    if (!word || isInsideText(textBefore(document, position))) return undefined;
    const signature = signaturesFor(document).get(document.getText(word));
    const isCall = document.lineAt(word.end.line).text.slice(word.end.character).trimStart().startsWith('(');
    if (!signature || !isCall) return undefined;

    const text = new vscode.MarkdownString().appendCodeblock(signature, LANGUAGE);
    const summary = summariesIn(document.getText()).get(document.getText(word));
    const { description, example, result } = summary ? { description: summary } : helpFor(document.getText(word), signature) ?? {};
    if (description) text.appendText(description);
    if (example) text.appendCodeblock(example, LANGUAGE);
    if (result) text.appendText('Result:').appendCodeblock(result, 'text');
    return new vscode.Hover(text, word);
}

/** What is known about a built-in function, but not about one of the program with the same name. @param {string} name @param {string} signature */
function helpFor(name, signature) {
    const builtin = builtins.get(name);
    return builtin?.signature === signature ? builtin : undefined;
}

/** Once a day, tells about a new version of moisil, because only the extension is updated by itself. @param {vscode.Memento} memory */
async function checkForUpdate(memory) {
    const now = Date.now();
    if (!vscode.workspace.getConfiguration('turboMoisil').get('checkForUpdates', true)) return;
    if (now - memory.get('lastUpdateCheck', 0) < DAY) return;
    const program = findProgram();
    if (!program) return;
    try {
        const response = await fetch(LATEST_RELEASE, { signal: AbortSignal.timeout(CHECK_TIMEOUT) });
        if (!response.ok) return;
        const latest = String((/** @type {any} */ (await response.json())).tag_name).replace(/^v/, '');
        await memory.update('lastUpdateCheck', now);
        if (memory.get('lastVersionShown') === latest || !isNewer(latest, await versionOf(program))) return;
        await memory.update('lastVersionShown', latest);
        const answer = await vscode.window.showInformationMessage(`Turbo Moisil ${latest} is available. The program moisil on this computer is older.`, DOWNLOAD);
        if (answer === DOWNLOAD) await vscode.env.openExternal(vscode.Uri.parse(RELEASES));
    } catch {
        // Without the Internet, the next start tries again
    }
}

/** What moisil --version prints. Before 0.5.0 it did not exist, and the answer was an error. @param {string} program @returns {Promise<string>} */
const versionOf = program => new Promise(resolve =>
    execFile(program, ['--version'], { timeout: CHECK_TIMEOUT }, (error, output) => resolve(error ? '' : output)));

module.exports = { activate };
