namespace TurboMoisil.Language;

public sealed partial class TypeChecker
{
    // Later ones are often only consequences of the first
    private const int MaxErrors = 20;

    /// <summary>A wrong statement that only repeats an error already found, because it uses a variable whose type is not known.</summary>
    private sealed class ConsequenceException : Exception;

    private readonly List<Problem> _problems = [];
    private int _errorCount;

    /// <summary>
    /// Finds as many problems as possible. After a mistake in the syntax the rest cannot be understood, so there is only one of that kind.
    /// </summary>
    public static IReadOnlyList<Problem> FindProblems(string source)
    {
        var checker = new TypeChecker();
        try
        {
            checker.CheckProgram(Parser.Parse(source));
        }
        catch (LanguageException error)
        {
            checker.Report(error);
        }
        return [.. checker._problems.OrderBy(problem => (problem.Line, problem.Column))];
    }

    private void Report(LanguageException error)
    {
        if (++_errorCount <= MaxErrors) _problems.Add(new Problem(error.Line, error.Column, error.Message) { Earlier = error.Earlier });
    }

    private void Warn(int line, int column, string message) => _problems.Add(new Problem(line, column, message, IsWarning: true));

    // Checks one part of the program. If it is wrong, everything is as before, so that the next part can be checked.
    private bool Attempt(Action check)
    {
        var (scopes, loops, successes, state) = (_scopes.Count, _loops.Count, _successes.Count, _state);
        try
        {
            check();
            return true;
        }
        catch (Exception error) when (error is LanguageException or ConsequenceException)
        {
            if (error is LanguageException found) Report(found);
            while (_scopes.Count > scopes) _scopes.Pop();
            while (_loops.Count > loops) _loops.Pop();
            while (_successes.Count > successes) _successes.Pop();
            _state = state;
            return false;
        }
    }

    private void CheckStatements(IReadOnlyList<Stmt> statements)
    {
        var isReported = false;
        foreach (var statement in statements)
        {
            if (!_state.IsReachable && !isReported)
            {
                Warn(statement.Line, statement.Column, Messages.NeverRuns);
                isReported = true;
            }
            if (!Attempt(() => CheckStatement(statement))) AssumeCorrect(statement);
        }
    }

    // What the wrong statement declares and changes is taken as done, so that it does not cause other errors
    private void AssumeCorrect(Stmt statement)
    {
        if (statement is VariableStmt { Type: var type, Name: var name } declaration && FindVariable(name) is null)
        {
            // The type can also be the wrong part
            var known = MoiType.Unknown;
            var isKnown = type is not null && AttemptQuietly(() => known = Resolve(type));
            _scopes.Peek()[name] = new Variable(name, known)
            {
                IsBroken = !isKnown, IsConstant = declaration.IsConstant, IsUsed = true, Argument = declaration.Argument?.Name
            };
            _state = _state.Assign(FindVariable(name)!, notNull: true);
        }
        foreach (var changed in ChangedVariables.In(statement))
        {
            if (FindVariable(changed) is { } variable) _state = _state.Assign(variable, _state.IsNotNull(variable));
        }
    }

    private static bool AttemptQuietly(Action check)
    {
        try
        {
            check();
            return true;
        }
        catch (LanguageException)
        {
            return false;
        }
    }

    private void CloseScope()
    {
        foreach (var variable in _scopes.Pop().Values)
        {
            if (variable is { IsUsed: false, Line: > 0 }) Warn(variable.Line, variable.Column, Messages.NeverUsed(variable.Name));
        }
    }
}
