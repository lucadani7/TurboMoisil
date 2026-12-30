# A short history of programming languages

And, where there is one, the resemblance to Turbo Moisil.

There are thousands of programming languages, and nobody has a full list. Here are only some of those that brought something new, or that many people have used. A resemblance does not mean that the idea was taken from there, and not even that it was first there: good ideas are found many times.

- [Before the languages](#before-the-languages)
- [1950 to 1969: the first ones](#1950-to-1969-the-first-ones)
- [1970 to 1989: the languages of schools and systems](#1970-to-1989-the-languages-of-schools-and-systems)
- [1990 to 1999: the Internet](#1990-to-1999-the-internet)
- [Since 2000: fewer mistakes](#since-2000-fewer-mistakes)
- [The family album](#the-family-album)

The years are those when a language was first presented or could first be used. Many were started earlier, and sources sometimes differ by a year or two.

## Before the languages

| Year | What | Who | Why it matters | In Turbo Moisil |
|---|---|---|---|---|
| 1843 | A program for the Analytical Engine | Ada Lovelace | It describes how a machine that was never finished could calculate Bernoulli numbers | Exact fractions, which these numbers need |
| 1945 | Plankalkül | Konrad Zuse | One of the first designs of a high-level language, without a computer to run it for decades | |
| 1949 | Short Code | John Mauchly, William Schmitt | Formulas instead of the codes of the machine | |

## 1950 to 1969: the first ones

| Year | Language | Who | What was new | In Turbo Moisil |
|---|---|---|---|---|
| 1952 | Autocode | Alick Glennie | A program that translates another program: a compiler | |
| 1957 | Fortran | John Backus and his team, IBM | Formulas almost as in mathematics, and fast | The power is also `**` |
| 1958 | Lisp | John McCarthy | Lists, recursion, symbolic calculations, and memory that is freed by itself | Symbolic calculations, and memory that is freed by itself |
| 1959 | COBOL | the CODASYL committee, after the ideas of Grace Hopper | Programs for companies, written almost in English | |
| 1960 | ALGOL 60 | an international committee, with John Backus and Peter Naur | Blocks, and a grammar written with exact rules | Blocks: a variable exists only in the block where it is declared |
| 1962 | SNOBOL | David Farber, Ralph Griswold, Ivan Polonsky | Work with texts | |
| 1964 | BASIC | John Kemeny, Thomas Kurtz | Programming for all the students, not only for those from science | The same wish: to be easy to start with |
| 1966 | APL | Kenneth Iverson | One sign for a whole operation on a table of numbers | Whole operations are also built in, but they have names: `sort`, `sum` |
| 1966 | ALGOL W | Niklaus Wirth, Tony Hoare | The null reference, which Hoare later called his "billion-dollar mistake" | A type without `?` is [never `null`](README.md#null) |
| 1967 | Simula 67 | Ole-Johan Dahl, Kristen Nygaard | Classes and objects | [Classes](README.md#classes), but without inheritance |
| 1967 | Logo | Wally Feurzeig, Seymour Papert, Cynthia Solomon | A language for children, with a turtle that draws | The same idea that a language can be made for learning |
| 1968 | Macsyma | Carl Engelman, William Martin, Joel Moses | Integrals and equations solved with formulas | `integral`, `limit` and `solve` |

In 1967 there was also something that was not a language. In the article [Nondeterministic Algorithms](https://doi.org/10.1145/321420.321422), **Robert Floyd** added to flowcharts a `choice` between values, and marked the ends with `success` or `failure`. These are almost the words of the [`search`](README.md#nondeterministic-algorithms) from Turbo Moisil and of Alk.

## 1970 to 1989: the languages of schools and systems

| Year | Language | Who | What was new | In Turbo Moisil |
|---|---|---|---|---|
| 1970 | **Pascal** | Niklaus Wirth | A small and clean language, made for teaching | A half of our name. Also `function`, with the type of the result at the end, after `:`, and `in` for sets. But [`div` is something else](README.md#div-and-intdiv-are-functions) |
| 1970 | Forth | Charles Moore | A stack that the programmer sees | |
| 1972 | **C** | Dennis Ritchie | Close to the machine, but not tied to one | Braces, `&&`, `+=`, `c ? a : b` and the classic `for`. Not `++` |
| 1972 | Smalltalk | Alan Kay, Dan Ingalls, Adele Goldberg | Everything is an object | Integers of any size and exact fractions |
| 1972 | Prolog | Alain Colmerauer, Philippe Roussel | You say what is true, and the language looks for the answer | `search` also goes back after a wrong choice |
| 1973 | ML | Robin Milner | Types that nobody writes, but that are still checked | `var`, which takes the type from the value |
| 1974 | SQL | Donald Chamberlin, Raymond Boyce | You ask for data, without saying how to find it | `null`, but [with other rules](README.md#operations-with-null-are-forbidden) |
| 1975 | Scheme | Guy Steele, Gerald Sussman | A very small Lisp | Exact fractions |
| about 1978 | MATLAB | Cleve Moler | First a calculator for matrices, for his students | The type `matrix` |
| 1980 | Maple | Keith Geddes, Gaston Gonnet | Symbolic mathematics on small computers | Exact results, like `sqrt(2)` |
| 1983 | Ada | Jean Ichbiah and his team | Programs that are not allowed to fail, as in airplanes. Named after Ada Lovelace | Named after Grigore Moisil, and also `1_000_000` |
| 1983 | **Turbo Pascal** | Anders Hejlsberg, Borland | Not a new language, but a fast Pascal, with the editor and the compiler in one program | The other half of our name |
| 1985 | **C++** | Bjarne Stroustrup | Classes for C, without losing speed | Comments with `//`, which are older, from BCPL. Its `struct` is like an `open class`. But a `switch` needs no `break` here |
| 1986 | Eiffel | Bertrand Meyer | Rules that every object of a class must follow | `check()` in a class, but only after an object is created |
| 1986 | Erlang | Joe Armstrong, Robert Virding, Mike Williams | Thousands of small processes, for telephone networks | |
| 1987 | Perl | Larry Wall | Short programs for texts, with many ways to do the same thing | The opposite: `"5" + 1` is an error |
| 1988 | Mathematica | Stephen Wolfram | A whole system for mathematics, with its own language | Exact results, and thousands of functions there against hundreds here |

## 1990 to 1999: the Internet

| Year | Language | Who | What was new | In Turbo Moisil |
|---|---|---|---|---|
| 1990 | Haskell | a committee, with Simon Peyton Jones, Paul Hudak and Philip Wadler | Functions as in mathematics, which change nothing outside them | Lists described by a rule: `[x ** 2 for (x in v)]` |
| 1991 | **Python** | Guido van Rossum | Easy to read. It was started as a hobby around Christmas 1989 | Integers of any size, `**`, `in`, and lists described by a rule. But the types are checked before the start |
| 1993 | R | Ross Ihaka, Robert Gentleman | Statistics for everyone | [Statistics](README.md#statistics) too, but `variance` divides by `n`, and `sampleVariance` by `n - 1`, as in R |
| 1993 | Lua | Roberto Ierusalimschy, Luiz Henrique de Figueiredo, Waldemar Celes | A tiny language that lives inside other programs, often games | |
| 1995 | **Java** | James Gosling, Sun Microsystems | The same program on any computer: "write once, run anywhere" | The same program also runs on Windows, Mac and Linux, but without compiling it first. The types are written, objects are shared, and `case 1 ->` in a `switch`. But [there are no arrays](README.md#lists-and-arrays), only lists |
| 1995 | **JavaScript** | Brendan Eich | Programs in web pages. The first version was made in about ten days | Lists grow by themselves, and braces are used in the same way. But `"5" + 1` is `"51"` there and an error here: [more differences](comparisons.md#turbo-moisil-and-javascript) |
| 1995 | **PHP** | Rasmus Lerdorf | Web pages made on the server | `function`, `**` and `??`. But `"5" + 1` is `6` there and an error here: [more differences](comparisons.md#turbo-moisil-and-php) |
| 1995 | Ruby | Yukihiro Matsumoto | Programming should make the programmer happy | |
| 1996 | OCaml | Xavier Leroy and others | A fast ML, with objects | `var`, as in ML |

## Since 2000: fewer mistakes

| Year | Language | Who | What was new | In Turbo Moisil |
|---|---|---|---|---|
| 2000 | **C#** | Anders Hejlsberg and his team, Microsoft | Classes, and later many ideas from ML and Haskell | `moisil` is written in it. Also `int?` and `a ?? b` |
| 2004 | Scala | Martin Odersky | Objects and functions as in mathematics, together | |
| 2005 | F# | Don Syme | ML for .NET | |
| 2007 | Scratch | Mitchel Resnick and his group, MIT | Programs made of blocks, by children | Also made for learning, but with text |
| 2009 | Go | Robert Griesemer, Rob Pike, Ken Thompson | A small language, easy to learn as a whole | |
| 2009 | Dafny | Rustan Leino | The computer proves that a program is correct | Only `assert`, which checks but proves nothing |
| 2011 | Kotlin | JetBrains, with Andrey Breslav | A shorter Java, which is careful with `null` | `?` for types. The words `open class` [mean something else there](README.md#open-class-or-final-class) |
| 2011 | Dart | Lars Bak, Kasper Lund, Google | First an alternative to JavaScript in web pages, and later the language of Flutter, for applications on phones | `int?`, `a ?? b`, and two separate divisions: `/` and `~/` there, `div` and `intdiv` here |
| 2012 | Julia | Jeff Bezanson, Stefan Karpinski, Viral Shah, Alan Edelman | Science without choosing between easy and fast | Exact fractions, `1//3` there and `div(1, 3)` here |
| 2012 | TypeScript | Anders Hejlsberg and his team, Microsoft | Types for JavaScript | Mistakes with types are found before the start |
| 2014 | Swift | Chris Lattner and others, Apple | A safer language for phones | `int?` and `??` |
| 2015 | Rust | Graydon Hoare, then Mozilla and many others | Safe memory, without a price in speed | No `null` by surprise |
| 2019 | **Alk** | Dorel Lucanu, Alexandru-Ioan Lungu and others, Alexandru Ioan Cuza University of Iași | Algorithms written close to pseudocode, which can also be analyzed and proved | The closest to us in purpose: made for learning algorithms, and it also has `choose`, `success` and `failure`. [More about both](comparisons.md#turbo-moisil-and-alk) |
| 2026 | **Turbo Moisil** | Luca Daniel Ionescu | Classic algorithms and exact mathematics, with steps | That's us! |

The years of Rust and Alk are those of version 1.0. An [earlier form of Alk](https://github.com/kframework/alk-semantics) was started by Dorel Lucanu in 2013.

## The family album

If languages had relatives, Turbo Moisil would say:

- **The name** comes from Pascal, by way of Turbo Pascal, and from [Grigore Moisil](https://en.wikipedia.org/wiki/Grigore_Moisil).
- **The look** is that of C, Java and C#: braces, semicolons, and the type before the name.
- **The numbers** are like those of Smalltalk, Scheme and Python: integers have no limit, and fractions stay exact.
- **The formulas** are like those of Macsyma, Maple and Mathematica.
- **`search`** is a relative of Prolog, with the words of Robert Floyd.
- **What is missing** is also chosen: no `/`, no `++`, no inheritance. [The guide](README.md) says why.

One person is here three times: **Anders Hejlsberg** made Turbo Pascal, which gave us a part of the name, then C#, in which `moisil` is written, and then TypeScript.

If a year or a name is wrong, or a language is missing, please open an issue. A longer list, with fewer explanations, is the [timeline from Wikipedia](https://en.wikipedia.org/wiki/Timeline_of_programming_languages).
