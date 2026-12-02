# temporary probe: shape of the big vector result
imports "Parallel" from "snowFall";

let r = parallel(i = 1:2, n_threads = 2) {
    1:(100000 * i)
}

print("[STEP] result");
print(length(r));
str(r);
