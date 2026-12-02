# temporary probe script: inspect the Parallel::parallel return shape
imports "Parallel" from "snowFall";

print("[STEP] run parallel loop");
let r = parallel(x = 1:4, n_threads = 2) {
    x * 10;
};

print("[STEP] result");
print(r);
print(length(r));
str(r);

print("[STEP] two symbols");
let r2 = parallel(x = 1:3, y = c(10, 20, 30), n_threads = 2) {
    x + y;
};

print(r2);
print(length(r2));

print("[STEP] done");
