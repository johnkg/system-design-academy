// Expected tokens per round and speedup of speculative decoding, on fixed numbers so that the output is the same every run.

// Expected tokens produced per target pass: (1 - a^(g+1)) / (1 - a).
const expectedTokens = (acceptance, gamma) => (1 - acceptance ** (gamma + 1)) / (1 - acceptance);

// Tokens per round divided by the cost of a round in target passes.
const speedup = (acceptance, gamma, draftCost) => expectedTokens(acceptance, gamma) / (gamma * draftCost + 1);

for (const [acceptance, gamma, cost] of [[0.8, 4, 0.05], [0.5, 4, 0.05], [0.8, 1, 0.05], [0.8, 8, 0.05], [0.8, 4, 0.30]]) {
  console.log(`acceptance ${acceptance.toFixed(1)}, draft length ${gamma}, draft cost ${cost.toFixed(2)}: ${expectedTokens(acceptance, gamma).toFixed(3)} tokens per pass, speedup ${speedup(acceptance, gamma, cost).toFixed(2)}`);
}
