# temporary probe script 3: value transfer variants
imports "Parallel" from "snowFall";

print("[STEP] string body");
let r1 = parallel(x = 1:2, n_threads = 2) {
    "OK!";
}
print(r1);
str(r1);

print("[STEP] symbol body");
let r2 = parallel(x = 1:2, n_threads = 2) {
    x;
}
print(r2);
str(r2);

print("[STEP] done");
