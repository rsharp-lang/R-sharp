# temporary probe: does the closure body really run in the slave process?
imports "Parallel" from "snowFall";

let probe_dir = "G:/GCModeller/src/R-sharp/test/parallel/workspace/probe";
dir.create(probe_dir, recursive = TRUE);

print("[STEP] run parallel with absolute path write");
let r = parallel(i = 1:2, n_threads = 2) {
    print(sprintf("HELLO-FROM-SLAVE-%d", i));
    writeLines(sprintf("value-%d", i), con = sprintf("G:/GCModeller/src/R-sharp/test/parallel/workspace/probe/task_%d.txt", i));
}

print("[STEP] done");
