# temporary probe: capture the slave process log via --redirect_stdout
imports "Parallel" from "snowFall";

let probe_dir = "G:/GCModeller/src/R-sharp/test/parallel/workspace/probe";
dir.create(probe_dir, recursive = TRUE);

print("[STEP] run parallel in debug mode");
let r = parallel(i = 1:1, n_threads = 1, debug = TRUE) {
    print(sprintf("HELLO-FROM-SLAVE-%d", i));
    writeLines(sprintf("value-%d", i), con = sprintf("G:/GCModeller/src/R-sharp/test/parallel/workspace/probe/task_%d.txt", i));
}

print("[STEP] done");
