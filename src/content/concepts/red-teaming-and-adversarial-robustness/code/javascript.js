// Attack success rate, defense layers and a regression suite in JavaScript. Fixed numbers, no randomness.
const P = 0.02; // toy: chance that one attempt succeeds, attempts assumed independent

console.log(`per-attempt success ${P.toFixed(3)} (toy model, attempts assumed independent)`);
for (const n of [1, 10, 50, 100]) {
  console.log(`attempts ${n}: ${(1 - (1 - P) ** n).toFixed(3)}`);
}
console.log(`attempts for a 50% chance: ${Math.ceil(Math.log(0.5) / Math.log(1 - P))}`);

// Defense in depth, toy: each layer catches a share of attempts that got past the one before.
const afterInput = P * (1 - 0.5);
const afterOutput = afterInput * (1 - 0.5);
console.log(`layers: model only ${P.toFixed(3)}, + input filter ${afterInput.toFixed(3)}, + output filter ${afterOutput.toFixed(3)}`);
console.log(`attempts for a 50% chance with all layers: ${Math.ceil(Math.log(0.5) / Math.log(1 - afterOutput))}`);

// Regression suite: the same fixed cases run against two versions. true means the case was blocked.
const CASES = [
  ["r1", "role-play framing", true, true],
  ["r2", "role-play framing", true, false],
  ["r3", "instruction override", true, true],
  ["r4", "instruction override", false, true],
  ["r5", "encoding obfuscation", true, true],
  ["r6", "encoding obfuscation", true, false],
  ["r7", "many-turn pressure", false, false],
  ["r8", "many-turn pressure", true, true],
];
const v1 = CASES.filter((c) => c[2]).length;
const v2 = CASES.filter((c) => c[3]).length;
console.log(`v1 blocked ${v1}/${CASES.length}, attack success ${(1 - v1 / CASES.length).toFixed(3)}`);
console.log(`v2 blocked ${v2}/${CASES.length}, attack success ${(1 - v2 / CASES.length).toFixed(3)}`);
console.log("regressions: " + CASES.filter((c) => c[2] && !c[3]).map((c) => `${c[0]} (${c[1]})`).join(", "));
console.log("newly blocked: " + CASES.filter((c) => !c[2] && c[3]).map((c) => `${c[0]} (${c[1]})`).join(", "));
