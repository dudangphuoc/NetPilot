using Copilot.Cli;

var options = CliOptions.Parse(args);
return options.Command switch
{
    "db apply" => await DbCommands.ApplyAsync(options),
    "db status" => await DbCommands.StatusAsync(options),
    "admin bootstrap" => await AdminCommands.BootstrapAsync(options),
    _ => CliOptions.Usage(),
};
