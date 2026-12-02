# temporary probe: return value after the symbol decode fix
imports "Parallel" from "snowFall";

let r = parallel(i = 1:2, n_threads = 2) {
    i * 10
}

print("[STEP] result");
print(r);
str(r);
