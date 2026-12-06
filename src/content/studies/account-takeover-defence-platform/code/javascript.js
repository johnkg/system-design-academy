// Rate limits per IP, account and device, a breached-password check, a risk score with step-up, session revocation,
// recovery-flow limits, an alert rule and the friction against fraud trade-off, in JavaScript.
// All numbers are an example, not measurements. This is a defensive sketch: it counts and decides, it does not log in anywhere.
import { createHash } from "node:crypto";

// 1. Limits per IP, per account and per device in one 10 minute window. The first limit that is passed names the reason.
const LIMITS = [["ip", 30], ["account", 5], ["device", 10]];

function runWindow(label, attempts) {
  const counts = { ip: new Map(), account: new Map(), device: new Map() };
  const limited = { ip: 0, account: 0, device: 0 };
  let allowed = 0;
  for (const attempt of attempts) {
    let reason = null;
    for (const [kind, limit] of LIMITS) {
      const next = (counts[kind].get(attempt[kind]) || 0) + 1;
      counts[kind].set(attempt[kind], next);
      if (reason === null && next > limit) reason = kind;
    }
    if (reason === null) allowed += 1;
    else limited[reason] += 1;
  }
  console.log(`${label}: allowed ${allowed}, limited by ip ${limited.ip}, by account ${limited.account}, by device ${limited.device}`);
}

const range = (n) => Array.from({ length: n }, (_, i) => i + 1);
runWindow("one IP tries 60 accounts", range(60).map((i) => ({ ip: "ip-1", account: `user-${i}`, device: `dev-${i}` })));
runWindow("60 IPs try one account", range(60).map((i) => ({ ip: `ip-${i}`, account: "user-1", device: `dev-${i}` })));
runWindow("300 IPs try 300 accounts once each", range(300).map((i) => ({ ip: `ip-${i}`, account: `user-${i}`, device: `dev-${i}` })));

// 2. A spread-out wave passes every per-key limit, so also watch the failure rate of the whole service against its normal rate.
const BASELINE_FAIL_PCT = 8;
for (const [label, total, failed] of [["normal ten minutes", 1000, 70], ["spread-out wave", 300, 285]]) {
  const pct = Math.floor((100 * failed) / total);
  console.log(`${label}: ${failed} of ${total} failed (${pct}%), baseline ${BASELINE_FAIL_PCT}%: ${pct >= 3 * BASELINE_FAIL_PCT ? "flag a wave" : "normal"}`);
}

// 3. Breached-password check. Only the first 5 hex characters of the hash leave the login service, and the match is made locally.
const sha256 = (text) => createHash("sha256").update(text).digest("hex");
const breached = new Map();
for (const pw of ["password123", "letmein2020", "summer2019!"]) {
  const h = sha256(pw);
  if (!breached.has(h.slice(0, 5))) breached.set(h.slice(0, 5), new Set());
  breached.get(h.slice(0, 5)).add(h.slice(5));
}
for (const pw of ["password123", "correct horse battery staple"]) {
  const h = sha256(pw);
  const found = (breached.get(h.slice(0, 5)) || new Set()).has(h.slice(5));
  console.log(`${pw}: ${found ? "in a breach list, ask for a new password" : "not in the list"}`);
}

// 4. Risk score from signals, with a step-up and a block threshold.
const WEIGHTS = { newDevice: 30, newCountry: 25, hostingIp: 20, manyAccountsFromIp: 25, breachedPassword: 30 };
const STEP_UP = 30;
const BLOCK = 80;
function risk(signals) {
  const score = signals.reduce((sum, s) => sum + WEIGHTS[s], 0);
  return [score, score >= BLOCK ? "block and notify the user" : score >= STEP_UP ? "step-up" : "allow"];
}
const cases = [[], ["newDevice"], ["newDevice", "newCountry"], ["newDevice", "hostingIp", "manyAccountsFromIp"], ["newDevice", "newCountry", "hostingIp", "manyAccountsFromIp"]];
for (const signals of cases) {
  const [score, action] = risk(signals);
  console.log(`signals [${signals.join(", ")}]: score ${score}, ${action}`);
}
for (const since of [120, 600]) { // a sensitive action asks again when the last step-up is older than 300 seconds
  console.log(`change of payout account, last step-up ${since} s ago: ${since > 300 ? "step-up" : "allow"}`);
}

// 5. Sessions: a token holds the account's session version, so one change revokes every session at once.
const account = { version: 1 };
const revokedIds = new Set();
const check = (token) => (revokedIds.has(token.id) ? "revoked" : token.version === account.version ? "valid" : "revoked, version is old");
const s1 = { id: "s1", version: 1 };
const s2 = { id: "s2", version: 1 };
console.log(`s1 ${check(s1)}, s2 ${check(s2)}`);
revokedIds.add("s2");
console.log(`after the user ends s2: s1 ${check(s1)}, s2 ${check(s2)}`);
account.version += 1; // password reset
const s3 = { id: "s3", version: account.version };
console.log(`after a password reset: s1 ${check(s1)}, s3 ${check(s3)}`);

// 6. Recovery: at most 3 reset requests an hour for an account, a token that works once for 900 seconds, one reply for every address.
const RESET_TTL = 900;
const MAX_PER_HOUR = 3;
const requests = [];
function requestReset(t, known) {
  if (!known) return "same reply, nothing sent";
  if (requests.filter((r) => t - r < 3600).length >= MAX_PER_HOUR) return "same reply, refused by the limit";
  requests.push(t);
  return "same reply, link sent";
}
for (const [t, known] of [[0, true], [60, true], [120, true], [180, true], [200, false]]) {
  console.log(`reset request at ${t} s, ${known ? "known" : "unknown"} address: ${requestReset(t, known)}`);
}
const used = new Set();
function useLink(id, issuedAt, now) {
  if (used.has(id)) return "refused, already used";
  if (now - issuedAt > RESET_TTL) return "refused, expired";
  used.add(id);
  return "password changed, sessions revoked, user notified";
}
for (const [id, issued, now] of [["link-1", 0, 600], ["link-1", 0, 700], ["link-2", 60, 961]]) {
  console.log(`${id} used at ${now} s: ${useLink(id, issued, now)}`);
}

// 7. Friction against fraud at three step-up thresholds. 5 million sign-ins, 10,000 attacker sign-ins with the right password,
// 30 percent of accounts with MFA, 5 percent of challenged people give up.
const LEGIT = 5000000;
const ATTACKER = 10000;
const MFA_PCT = 30;
const GIVE_UP_PCT = 5;
for (const [threshold, legitTenths, caughtPct] of [[30, 250, 96], [60, 40, 85], [90, 5, 40]]) {
  const challenged = Math.floor((LEGIT * legitTenths) / 1000);
  const gaveUp = Math.floor((challenged * GIVE_UP_PCT) / 100);
  const exposed = ATTACKER * (100 - MFA_PCT);
  const takeovers = Math.floor((exposed * (100 - caughtPct)) / 10000);
  const stopped = Math.floor((exposed * caughtPct) / 10000);
  const tenths = Math.floor((challenged * 10) / stopped);
  console.log(`threshold ${threshold}: ${challenged} challenged, ${gaveUp} gave up, ${takeovers} takeovers, ${Math.floor(tenths / 10)}.${tenths % 10} challenged per takeover stopped`);
}

// 8. An alert and the first steps of a playbook.
function severity(flagged) {
  return flagged < 100 ? "ticket" : flagged < 1000 ? "page the on-call engineer" : "declare an incident";
}
const flagged = 1050;
console.log(`${flagged} accounts flagged: ${severity(flagged)}`);
["revoke sessions and tokens", "require a password reset at next sign-in", "notify each user", "tighten the step-up threshold", "write the audit record"].forEach((step, i) => {
  console.log(`playbook step ${i + 1}: ${step} for ${flagged} accounts`);
});
