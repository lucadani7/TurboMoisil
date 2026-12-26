using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class ClassTests
{
    private const string Classes =
        """
        open class Student { string name; int mark; }
        open class Node { int value; Node? next; }
        final class Account {
            int balance;
            function deposit(int amount): void { assert(amount > 0); balance += amount; }
            function getBalance(): int { return balance; }
            function moveTo(Account other, int amount): void { balance -= amount; other.balance += amount; }
            function twice(int amount): void { deposit(amount); deposit(amount); }
        }
        open class Numbers {
            int[] items;
            function add(int item): Numbers { append(items, item); return Numbers(items); }
            function len(): int { return len(items); }
            function print(): void { print("numbers", items); }
        }

        """;

    private static string Run(string statements) => Moi.RunProgram(Classes + Moi.InMain(statements));

    private static string ErrorIn(string source) => Assert.Throws<LanguageException>(() => Moi.RunProgram(source)).Message;

    [Theory]
    [InlineData("var ana = Student(\"Ana\", 10); ana.mark = 9; ana.mark += 1; print(ana, ana.name);", "Student(name: \"Ana\", mark: 10) Ana")]
    [InlineData("var a = Student(\"A\", 1); var b = a; b.mark = 2; print(a.mark);", "2")]
    [InlineData("var a = Student(\"A\", 1); var b = copyOf(a); print(equals(a, b)); b.mark = 2; print(a.mark, equals(a, b));", "true\n1 false")]
    [InlineData("Student[] v = [Student(\"A\", 1), Student(\"B\", 2)]; v[1].mark *= 5; for (s in v) { s.mark += 1; } swap(v[0].mark, v[1].mark); print(v);", "[Student(name: \"A\", mark: 11), Student(name: \"B\", mark: 2)]")]
    [InlineData("var v = [Student(\"A\", 1)]; print(Student(\"A\", 1) in v, Student(\"A\", 2) in v);", "true false")]
    [InlineData("Student? s = null; print(s == null); s = Student(\"A\", 1); print(s.name);", "true\nA")]
    [InlineData("map<string, Student> m = map(); m[\"x\"] = Student(\"A\", 1); var s = m[\"x\"]; if (s != null) { s.mark = 7; } print(m);", "{\"x\": Student(name: \"A\", mark: 7)}")]
    public void Shares_the_fields_of_an_open_class(string statements, string expected) => Assert.Equal(expected, Run(statements));

    [Theory]
    [InlineData("var a = Account(100); a.deposit(50); print(a.getBalance(), a);", "150 Account(...)")]
    [InlineData("var a = Account(100); var b = Account(0); a.moveTo(b, 30); b.twice(5); print(a.getBalance(), b.getBalance());", "70 40")]
    [InlineData("var n = Numbers([]); n.add(1).add(2).print(); print(n.len());", "numbers [1, 2]\n2")]
    public void Calls_functions_of_objects(string statements, string expected) => Assert.Equal(expected, Run(statements));

    [Theory]
    [InlineData("Node? list = null; for (k in range(1, 4)) { list = Node(k, list); } var node = list; while (node != null) { print(node.value); node = node.next; }", "3\n2\n1")]
    [InlineData("var a = Node(1, null); a.next = a; print(a, [a, a]);", "Node(value: 1, next: Node(...)) [Node(value: 1, next: Node(...)), Node(value: 1, next: Node(...))]")]
    [InlineData("var a = Node(1, null); a.next = a; var b = Node(1, null); b.next = b; print(equals(a, b)); b.value = 2; print(equals(a, b));", "true\nfalse")]
    [InlineData("Node? a = null; Node? b = null; for (k in range(1, 5000)) { a = Node(k, a); b = Node(k == 1 ? 0 : k, b); } print(equals([a], [b]));", "false")]
    [InlineData("Node? a = null; Node? b = null; for (k in range(1, 5000)) { a = Node(k, a); b = Node(k, b); } print(equals([a], [b]), len(concat(a)) < 5000);", "true true")]
    public void Objects_can_refer_to_others(string statements, string expected) => Assert.Equal(expected, Run(statements));

    [Theory]
    [InlineData("open class C { double x; rational r; matrix m; } function main(): void { var c = C(1, 2, [[1, 2], [3, 4]]); c.x += 1; print(c); }", "C(x: 2.0, r: 2, m: [[1, 2], [3, 4]])")]
    [InlineData("open class C { int e; int i; function f(): int { return e * i; } } function main(): void { print(C(3, 4).f(), i ** 2); }", "12 -1")]
    [InlineData("function main(): void { int[] v = [0, 0, 0]; var c = Counter(0); v[c.next()] += 5; print(v, c.n); } open class Counter { int n; function next(): int { n += 1; return n; } }", "[0, 5, 0] 1")]
    [InlineData("final class C { } function main(): void { var open = 1; var final = 2; print(C(), open + final); }", "C() 3")]
    [InlineData("open class A { B[] items; } open class B { A? parent; } function main(): void { var a = A([]); append(a.items, B(a)); print(a); }", "A(items: [B(parent: A(...))])")]
    public void Runs_programs(string source, string expected) => Assert.Equal(expected, Moi.RunProgram(source));

    [Theory]
    [InlineData("var v = [Student(\"B\", 2), Student(\"A\", 2), Student(\"C\", 1)]; sortBy(v, \"mark\"); for (s in v) { print(s.name); }", "C\nB\nA")]
    [InlineData("var v = [Student(\"B\", 2), Student(\"A\", 2), Student(\"C\", 1)]; sortBy(v, \"name\"); sortBy(v, \"mark\"); for (s in v) { print(s.name); }", "C\nA\nB")]
    [InlineData("Student[] v = []; sortBy(v, \"mark\"); print(v);", "[]")]
    [InlineData("var v = [Student(\"A\", 2), Student(\"B\", 1)]; var same = v; sortBy(v, \"mark\"); reverse(v); print(same[0].name);", "A")]
    public void Sorts_objects_by_a_field(string statements, string expected) => Assert.Equal(expected, Run(statements));

    [Fact]
    public void A_final_class_can_sort_by_its_own_field() =>
        Assert.Equal("1\n2", Moi.RunProgram(
            """
            final class Item {
                int size;
                function getSize(): int { return size; }
                function order(Item[] items): void { sortBy(items, "size"); }
            }
            function main(): void {
                var v = [Item(2), Item(1)];
                v[0].order(v);
                for (item in v) { print(item.getSize()); }
            }
            """));

    [Theory]
    [InlineData("sortBy([Student(\"A\", 1)], \"age\");", "Student has no field named age")]
    [InlineData("sortBy([Account(1)], \"balance\");", "balance is hidden: Account is a final class, so only its functions can use its fields")]
    [InlineData("sortBy([Account(1)], \"deposit\");", "deposit is a function, so write deposit(...)")]
    [InlineData("sortBy([Node(1, null)], \"next\");", "Values of type Node? have no order")]
    [InlineData("var field = \"mark\"; sortBy([Student(\"A\", 1)], field);", Messages.FieldNameInQuotes)]
    [InlineData("sortBy([3, 1], \"mark\");", "sortBy needs a list of objects, but the elements are int: use sort(...)")]
    [InlineData("sortBy([Student(\"A\", 1), null], \"mark\");", "sortBy needs a list of objects where none can be null")]
    public void Explains_errors_in_sortBy(string statements, string expected) => Assert.Equal(expected, ErrorIn(Classes + Moi.InMain(statements)));

    [Theory]
    [InlineData("var a = Account(1); a.balance = 0;", "balance is hidden: Account is a final class, so only its functions can use its fields")]
    [InlineData("print(Account(1).balance);", "balance is hidden: Account is a final class, so only its functions can use its fields")]
    [InlineData("print(Account(1).getBalance);", "getBalance is a function, so write getBalance(...)")]
    [InlineData("print(Student(\"A\", 1).name());", "name is a field, so write it without parentheses")]
    [InlineData("print(Student(\"A\", 1).age);", "Student has no field named age")]
    [InlineData("Student(\"A\", 1).go();", "Student has no function named go")]
    [InlineData("var s = Student(1, 2);", "Expected string, but this is int")]
    [InlineData("var s = new Student(\"A\", 1);", "Write Student(...), without new")]
    [InlineData("var Student = 5;", "There is already a class named Student")]
    [InlineData("print(Student(\"A\", 1) == Student(\"A\", 1));", "Use equals() to compare the fields of two objects")]
    [InlineData("Student s; s.mark = 5;", "s is used before it has a value")]
    [InlineData("var a = Node(1, null); if (a.next != null) { print(a.next.value); }", "next may be null: put it in a variable and check that one with != null, or use ??")]
    [InlineData("var v = [1]; v.append(2);", "append is not part of the value: write append(...), with the value between parentheses")]
    [InlineData("var n = 5; print(n.size);", "Only objects of a class have fields, but this is int")]
    [InlineData("open class A { int x; }", "Classes can only be declared outside functions and other classes")]
    public void Explains_errors(string statements, string expected) => Assert.Equal(expected, ErrorIn(Classes + Moi.InMain(statements)));

    [Theory]
    [InlineData("open class A { int x; }", Messages.MissingMain)]
    [InlineData("function f(): void { }", Messages.MissingMain)]
    [InlineData("open class A { function main(): void { } }", Messages.MainOutsideClass)]
    [InlineData("final class A { function main(): void { } }", Messages.MainOutsideClass)]
    [InlineData("function main(): void { } final class A { function main(): void { } }", Messages.MainOutsideClass)]
    [InlineData("class A { int x; }", Messages.OpenOrFinal)]
    [InlineData("open class A { open class B { } }", Messages.NestedClass)]
    [InlineData("open class A { int x; function f(): int { return this.x; } }", Messages.NoThis)]
    [InlineData("open class A { int x = 5; }", "x gets its value when the object is created: A(...)")]
    [InlineData("open class A { print(1); }", "Expected a field, a function or '}', but found 'print'")]
    [InlineData("open class set { int x; }", "set is already a type, so choose another name for the class")]
    [InlineData("open class A { int x; int x; } function main(): void { }", "A already has a field or a function named x")]
    [InlineData("open class A { int x; } final class A { } function main(): void { }", "There is already a class named A")]
    [InlineData("open class A { B b; } open class B { A a; } function main(): void { }", "No A could ever be created, because b needs another one first: let it be null, with ? after its type")]
    [InlineData("open class A { int x; function f(int x): int { return x; } } function main(): void { }", "There is already a variable named x")]
    [InlineData("open class A { A? next; function f(): void { if (next != null) { next.f(); } } } function main(): void { }", "next may be null: put it in a variable and check that one with != null, or use ??")]
    public void Explains_errors_in_classes(string source, string expected) => Assert.Equal(expected, ErrorIn(source));

    [Fact]
    public void Prints_the_tree()
    {
        var tree = TreePrinter.Print(Parser.Parse("open class A { int x; function f(): int { return x; } } function main(): void { print(A(1).x, A(1).f()); }"));
        Assert.Contains("open class A", tree);
        Assert.Contains("+-- field x", tree);
        Assert.Contains("+-- call .f", tree);
    }
}
