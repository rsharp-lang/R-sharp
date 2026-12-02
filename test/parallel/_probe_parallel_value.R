# temporary probe script 2: closure return value
imports "Parallel" from "snowFall";

print("[STEP] single value body (no trailing semicolon)");
let r = parallel(x = 1:2, n_threads = 2) {
    x * 10
}
print(r);
print(length(r));
str(r);

print("[STEP] detectCores");
print(Parallel::detectCores());

print("[STEP] done");
