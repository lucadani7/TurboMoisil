# Mathematics, step by step

*Since 0.8.5. In older versions, `showSteps()` shows fewer explanations.*

After `showSteps();`, the functions for exact mathematics write their steps, like on a blackboard. This page shows what they explain, for somebody who learns alone and has nobody to ask. [Where to write `showSteps()`](README.md#where-to-write-showsteps-and-hidesteps)

- [Limits](#limits): [two ways](#two-ways), [what grows faster](#what-grows-faster), [another variable](#another-variable), and [absolute values](#absolute-values)
- [Equations](#equations): [with sines and cosines](#with-sines-and-cosines), [when something must not be 0](#when-something-must-not-be-0), and [with logarithms](#with-logarithms)
- [Integrals](#integrals): [by parts](#by-parts), [odd and even functions](#odd-and-even-functions), and [on parts of an interval](#on-parts-of-an-interval)
- [What is missing](#what-is-missing)

## Limits

### Two ways

Limits are learned before derivatives. So, when the rule of L'Hôpital is useful, there are two separate solutions: first without it, and then with it. Choose the one that you have learned.

```moi
function main(): void {
    showSteps();
    symbol x;
    print(limit(div(1 - cos(x), x ** 2), x, 0));
}
```

```
  limit: === Without L'Hopital ===
  limit: 0/0 says nothing yet
  limit: (1 - cos(x)) / x ** 2 goes to 1/2, because x goes to 0
  limit: nothing else remains, so the limit is 1/2
  limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
  limit: 0/0, so use L'Hopital: (1 - cos(x))' / (x ** 2)' = sin(x) / (2 * x)
  limit: 0/0, so use L'Hopital: (sin(x) / 2)' / (x)' = cos(x) / 2
  limit: so the limit is 1/2
1/2
```

- The rule of L'Hôpital is only for 0/0 and infinity/infinity. For other forms, like 0 * infinity, the formula is first written as a fraction.
- If it needs more than three derivatives, only the first way is shown.
- For some limits, like `div(x - sin(x), x ** 3)` at 0, only the way with derivatives is shown.
- If you can just put the number in the formula, that is the only step.

With square roots, both parts are multiplied by the conjugate:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(limit(sqrt(x ** 2 + x) - x, x, infinity));
}
```

```
  limit: infinity - infinity says nothing yet, so multiply and divide by x + sqrt(x ** 2 + x): x / (x + sqrt(x ** 2 + x))
  limit: infinity/infinity says nothing yet
  limit: divide both parts by x: 1 / (sqrt(x ** 2 + x) / x + 1), which goes to 1/2
  limit: divide both parts by x: sqrt(1 + 1 / x), which goes to 1
1/2
```

### What grows faster

When x goes to infinity, logarithms grow slower than powers of x, and powers of x grow slower than exponentials:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(limit(x ** div(1, x), x, infinity));
}
```

```
  limit: === Without L'Hopital ===
  limit: infinity ** 0 says nothing yet, so write x ** (1 / x) as e ** (ln(x) / x)
  limit: infinity/infinity says nothing yet
  limit: logarithms grow slower than powers of x, so ln(x) / x goes to 0
  limit: so the whole limit is e ** 0 = 1
  limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
  limit: infinity ** 0 says nothing yet, so write x ** (1 / x) as e ** (ln(x) / x)
  limit: infinity/infinity, so use L'Hopital: (ln(x))' / (x)' = 1 / x
  limit: so the whole limit is e ** 0 = 1
1
```

### Another variable

The limits that everybody knows, like the one of `sin(x) / x`, are for something that goes to 0. Near another point, a new variable brings the limit there:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(limit(div(tan(3 * x), tan(x)), x, div(pi, 2)));
}
```

```
  limit: === Without L'Hopital ===
  limit: let t = x - pi / 2, which goes to 0: the formula becomes tan(t) / tan(3 * t)
  limit: 0/0 says nothing yet
  limit: tan(t) / t goes to 1, because t goes to 0
  limit: tan(3 * t) / (3 * t) goes to 1, because 3 * t goes to 0
  limit: what remains is 1/3, so the limit is 1/3
  limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
  limit: infinity/infinity, so use L'Hopital: (tan(3 * x))' / (tan(x))' = 3 * cos(x) ** 2 / cos(3 * x) ** 2
  limit: 3 * cos(x) ** 2 / cos(3 * x) ** 2 is 3 * (cos(x) / cos(3 * x)) ** 2, so look only at cos(x) / cos(3 * x)
  limit: 0/0, so use L'Hopital: (cos(x))' / (cos(3 * x))' = sin(x) / (3 * sin(3 * x))
  limit: cos(x) / cos(3 * x) goes to -1/3, so the limit is 3 * (-1/3) ** 2 = 1/3
1/3
```

### Absolute values

`abs(x)` has a corner at 0, so it has no derivative there, and each side is looked at separately:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(diff(abs(x), x));
    print(limit(div(x ** 2, abs(x)), x, 0));
}
```

```
  diff: abs(x) is x where this is positive, and -x where it is negative, so (abs(x))' = x / abs(x)
  diff: abs(x) has a corner at x = 0, so there is no derivative there
x / abs(x)
  limit: to the left of x = 0, abs(x) is -x
  limit: so x ** 2 / abs(x) is -x there
  limit: -x has a value at x = 0, and this is the limit: 0
  limit: to the right of x = 0, abs(x) is x
  limit: so x ** 2 / abs(x) is x there
  limit: x has a value at x = 0, and this is the limit: 0
0
```

If the two sides give different numbers, like for `div(abs(x), x)` at 0, the limit does not exist, and the error tells both of them. `limitLeft` and `limitRight` are for one side only.

`sqrt(x ** 2)` is written as `abs(x)`, and not as `x`, because for x = -3 it is 3.

## Equations

### With sines and cosines

Their solutions repeat, so they are written with `k`, which is any integer. The steps tell where the angles come from:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(solve(sin(x), div(1, 2), x, R));
}
```

```
  solve: move everything to the left: sin(x) - 1/2 = 0
  solve: sin(x) = 1/2
  solve: sin(pi / 6) = 1/2, sin(pi - pi / 6) has the same value, and sin repeats after 2 * pi
  solve: x = pi / 6 + 2 * k * pi or x = 5 * pi / 6 + 2 * k * pi
[(pi / 6 + 2 * k * pi, for k in Z), (5 * pi / 6 + 2 * k * pi, for k in Z)]
```

Each change of the equation tells why it is allowed, for example why you can divide by the cosine:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(solve(sin(x), cos(x), x, 0, 2 * pi));
}
```

```
  solve: move everything to the left: sin(x) - cos(x) = 0
  solve: cos(x) = 0 is not a solution, because then sin(x) is 1 or -1, so we can divide by it
  solve: divide by cos(x): tan(x) - 1 = 0
  solve: tan(x) = 1
  solve: tan(pi / 4) = 1, and tan has this value again after every pi
  solve: x = pi / 4 + k * pi
  solve: between 0 and 2 * pi there is x = pi / 4, x = 5 * pi / 4
[pi / 4, 5 * pi / 4]
```

With two numbers instead of a set, like `0, 2 * pi` above, only the solutions between them remain.

An equation without solutions is explained too:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(solve(sin(x) + cos(x), 2, x, R));
}
```

```
  solve: move everything to the left: cos(x) + sin(x) - 2 = 0
  solve: cos(x) + sin(x) = r * sin(x + d), where r = sqrt(1 ** 2 + 1 ** 2) = sqrt(2) and tan(d) = 1, so d = pi / 4
  solve: divide by sqrt(2): sin(x + pi / 4) = sqrt(2)
  solve: sin(x + pi / 4) is always between -1 and 1, but sqrt(2), about 1.414, is larger than 1, so there is no solution here
[]
```

### When something must not be 0

A fraction does not exist where its lower part is 0, so some solutions are lost:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(solve(div(sin(2 * x), cos(x)), 0, x, R));
}
```

```
  solve: sin(2 * x) = 0
  solve: sin(0) = 0, and sin has this value again after every pi
  solve: 2 * x = k * pi
  solve: x = k * pi / 2
  solve: from x = k * pi / 2, the equation needs cos(x) ≠ 0, so only x = k * pi remains
[(k * pi, for k in Z)]
```

### With logarithms

`ln(x)` has the base e, `lg(x)` has the base 10, and `log(x, 3)` has any base you want. What is inside a logarithm must be positive, so the solutions are checked at the end:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(solve(lg(x) + lg(x - 3), 1, x, R));
}
```

```
  solve: the equation needs x > 3
  solve: lg(x * (x - 3)) = lg(10), so x * (x - 3) = 10
  solve: move everything to the left: x ** 2 - 3 * x - 10 = 0
  solve: the discriminant is (-3) ** 2 - 4 * 1 * (-10) = 49
  solve: x = (3 - 7) / 2 = -2
  solve: x = (3 + 7) / 2 = 5
  solve: x = -2 is not good, because the equation needs x > 3
  solve: x = 5 respects x > 3
[5]
```

## Integrals

Without ends, the result is an antiderivative, without the constant that can be added to it. With two ends, it is a number.

### By parts

```moi
function main(): void {
    showSteps();
    symbol x;
    print(integral(x * ln(x), x, 1, 2));
}
```

```
  integral: by parts, with u = ln(x) and v' = x, so u' = 1 / x and v = x ** 2 / 2: u * v = x ** 2 * ln(x) / 2, minus the integral of x / 2 dx
  integral: power: the integral of x dx is x ** 2 / 2
  integral: with F(x) = x ** 2 * ln(x) / 2 - x ** 2 / 4, F(2) - F(1) = 2 * ln(2) - 1 - (-1/4) = 2 * ln(2) - 3/4
2 * ln(2) - 3/4
```

Substitutions are written in the same way:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(integral(x * e ** (x ** 2), x, 0, 1));
}
```

```
  integral: let t = x ** 2, so dt = (2 * x) dx: the integral of e ** t / 2 dt
  integral: exponential: the integral of e ** t dt is e ** t
  integral: with F(x) = e ** (x ** 2) / 2, F(1) - F(0) = e / 2 - 1/2
e / 2 - 1/2
```

### Odd and even functions

From `-a` to `a`, the integral of an odd function is 0, and for an even function it is enough to look at one half. The odd terms of a sum disappear:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(integral(x ** 3 + x ** 2, x, -1, 1));
    print(integral(sin(x ** 3), x, -2, 2));
}
```

```
  integral: x ** 3 is an odd function, so its integral from -1 to 1 is 0, and only x ** 2 remains
  integral: f(-x) = f(x), so the function is even: from -1 to 1, the two halves are equal, so take twice the integral from 0 to 1
  integral: power: the integral of x ** 2 dx is x ** 3 / 3
  integral: with F(x) = x ** 3 / 3, F(1) - F(0) = 1/3 - 0 = 1/3
  integral: 2 * (1/3) = 2/3
2/3
  integral: f(-x) = -f(x), so the function is odd: from -2 to 2, the two halves have opposite signs and their sum is 0
0
```

The second one has no antiderivative that can be written simply, but its integral is 0 anyway.

This works up to infinity only if each half is finite. From `-infinity` to `infinity`, the integral of `x` is not 0: it does not have a value.

### On parts of an interval

An absolute value changes its formula where what is inside becomes 0, so the interval is cut there:

```moi
function main(): void {
    showSteps();
    symbol x;
    print(integral(abs(x - 1), x, 0, 3));
}
```

```
  integral: abs(x - 1) is 1 - x from x = 0 to x = 1, and x - 1 from x = 1 to x = 3
  integral: === From 0 to 1 ===
  integral: power: the integral of 1 - x dx is -(x - 1) ** 2 / 2
  integral: with F(x) = -(x - 1) ** 2 / 2, F(1) - F(0) = 0 - (-1/2) = 1/2
  integral: === From 1 to 3 ===
  integral: power: the integral of x - 1 dx is (x - 1) ** 2 / 2
  integral: with F(x) = (x - 1) ** 2 / 2, F(3) - F(1) = 2 - 0 = 2
  integral: === Together ===
  integral: 1/2 + 2 = 5/2
5/2
```

## What is missing

- Inequalities, like `x ** 2 < 4`, are not solved.
- An equation like `cos(x) = x` has no exact solution that can be written, so there is an error that says so.
- Some rules give their result without all the details, for example the integral of `tan(x) ** 2`.
- There is often a shorter way, which a person sees at once. The steps are correct, but they are not the only ones.
