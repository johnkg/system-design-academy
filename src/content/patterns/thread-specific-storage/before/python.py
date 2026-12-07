# Without the pattern: the request id lives in one shared global, so concurrent requests overwrite it.
# A fixed schedule replays two requests taking turns in one thread (a simulation, not real threads), so the output is the same on every run.

current_request_id = None  # shared by every request
wrong = 0


def log(request, step):  # deep helper: reads the id from the global
    global wrong
    seen = current_request_id
    if seen != request:
        wrong += 1
    print(f"request {request} {step}: log shows id {seen}{'' if seen == request else ' (WRONG)'}")


def start(request):
    global current_request_id
    current_request_id = request
    log(request, "start")


steps = {
    "start": start,
    "validate": lambda request: log(request, "validate"),
    "save": lambda request: log(request, "save"),
}

schedule = [("A", "start"), ("B", "start"), ("A", "validate"), ("B", "validate"), ("A", "save"), ("B", "save")]
for request, step in schedule:
    steps[step](request)
print(f"wrong log lines: {wrong}")
