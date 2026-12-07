// Without the pattern: the request id lives in one shared global, so concurrent requests overwrite it.
// A fixed schedule replays two requests taking turns in one thread (a simulation, not real threads), so the output is the same on every run.

let currentRequestId = null; // shared by every request

let wrong = 0;
function log(request, step) { // deep helper: reads the id from the global
  const seen = currentRequestId;
  if (seen !== request) wrong += 1;
  console.log(`request ${request} ${step}: log shows id ${seen}${seen === request ? "" : " (WRONG)"}`);
}

const steps = {
  start: (request) => { currentRequestId = request; log(request, "start"); },
  validate: (request) => log(request, "validate"),
  save: (request) => log(request, "save"),
};

const schedule = [["A", "start"], ["B", "start"], ["A", "validate"], ["B", "validate"], ["A", "save"], ["B", "save"]];
for (const [request, step] of schedule) steps[step](request);
console.log(`wrong log lines: ${wrong}`);
