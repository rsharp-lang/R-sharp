# Difference between ``R#`` parallel and parallel foreach

## foreach parallel

foreach parallel is a **build-in** parallel function in ``R#`` environment, it run depends on the thread parallel in the same process. which it means all of the task worker code run in parallel is in the same ``R#`` process but seperated by different task threads.

```r
# run loop in parallel
x = for(x in seq) %dopar% {
    # ...
}

# run loop in sequence
x = for(x in seq) {
    # ...
}
```

## snowfall parallel

the snowfall parallel in ``R#`` environment is a kind of thrid-part parallel api, it seperates the parallel task worker into different Rscript process.

```r
x = parallel(x = seq) {
    # task worker code run in different Rscript process
    # ...
}
```

# Distributed parallel computing (multiple physical machines)

besides the local multi-process mode, `Parallel::parallel` is able to run the task
workers on other physical machines via `ssh`. the master node still handles the loop
symbol dispatch (`GetSymbol`) and the result collection (`PushResult`), while each
worker is a `Rscript --parallel --delegate "Parallel::slave"` process which is started
on the target compute node by the `ssh` client.

## Requirements

1. the master node must be able to login the compute nodes with `ssh` **without password**
   (the launcher runs `ssh -o BatchMode=yes`, so a interactive password prompt is not allowed);
2. every compute node must have the **same version** of the R# runtime deployed
   (`Rscript.dll`, `snowFall.dll` and its dependencies);
3. all of the input files which is referenced by the task closure must be visible on the
   compute nodes, usually via the shared storage (example as the `nfs` mount);
4. the `master_host` must be a address which is reachable from the compute nodes: the
   worker connects back to the master node's `MasterContext` socket and the `bootstrap`
   socket via this address. multi-nic or vpn machines should always set this option
   explicitly.

## Example

```r
# compute node specification: [user@]host[:port]
let nodes = c("build@node1:22", "build@node2:22");

let result = parallel(file = raw_files,
                      n_threads  = 8,
                      hosts      = nodes,
                      ssh_key    = "~/.ssh/id_rsa",
                      rscript    = "/opt/r-sharp/Rscript.dll",
                      libpath    = "/opt/r-sharp",
                      master_host = "10.0.0.5") {

    require(Daisy);

    Daisy::dasy_task(file, workflow);
}
```

the tasks are assigned to the compute nodes by **round-robin**. the option list:

| option | type | default | description |
| --- | --- | --- | --- |
| `hosts` | character vector | `NULL` | `c("user@host:port", ...)`, a empty value keeps the local multi-process mode |
| `ssh_key` | string | `NULL` | the private key file path (`ssh -i`) |
| `ssh_port` | integer | `22` | the default ssh port when the host specification has no port part |
| `rscript` | string | derived from `libpath` | the `Rscript.dll` path on the compute node |
| `libpath` | string | `App.HOME` | the `--SetDllDirectory` value on the compute node |
| `master_host` | string | the ipv4 address of the master node | the `--host` value which is passed to the worker |
| `dry_run` | logical | `FALSE` | only print the generated commandline, do not start the worker process |
| `preflight` | logical | `TRUE` | validate the remote runtime and the shared input paths before start |

## Dry run

`dry_run = TRUE` only prints the commandline of each task together with the assigned
compute node, and it will not start any process. it is very useful for checking the
cluster configuration on a single machine:

```r
let plan = parallel(i = 1:4,
                    n_threads = 4,
                    hosts = c("build@node1:22", "build@node2:22"),
                    rscript = "/opt/r-sharp/Rscript.dll",
                    libpath = "/opt/r-sharp",
                    master_host = "10.0.0.5",
                    dry_run = TRUE) {

    i
}

print(plan);
```

## Preflight check

when `hosts` is not empty and `preflight = TRUE`, the master node will probe each
compute node via `ssh` before the tasks are started:

+ `test -f <rscript>`: the R# runtime exists on the node;
+ `test -e <path>`: every input file path which is referenced from the loop symbol
  values is visible on the node.

the preflight failure is reported with the node name and the missing path, example as:

```text
the distributed parallel preflight check is failed:
  the remote compute node requires the same version of the R# runtime,
  and all of the input files should be visible on every node via the shared storage(example as nfs).

  - [node1] missing shared path: /data/project/raw/a.mzML
```

set `preflight = FALSE` to skip this check.

## Regression tests

the R# script tests of the parallel computing is located at
`G:\GCModeller\src\R-sharp\test\parallel`:

```powershell
cd G:\GCModeller\src\R-sharp\test\parallel
.\run_parallel_tests.cmd
```

please read `test/parallel/README.md` for the details.
