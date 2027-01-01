{
  description = "cg-rwu: top-down action game built with OpenTK (dev shell)";

  inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";

  outputs =
    { nixpkgs, ... }:
    let
      systems = [ "x86_64-linux" ];
      forAllSystems = f: nixpkgs.lib.genAttrs systems (system: f nixpkgs.legacyPackages.${system});
    in
    {
      devShells = forAllSystems (pkgs: {
        default =
          let
            # The GLFW build bundled with OpenTK loads these at runtime (dlopen).
            runtimeLibs = with pkgs; [
              libGL
              wayland
              libxkbcommon
              libx11
              libxcursor
              libxi
              libxinerama
              libxrandr
            ];
          in
          pkgs.mkShell {
            packages = [
              pkgs.dotnet-sdk_9
              pkgs.roslyn-ls
            ];
            LD_LIBRARY_PATH = pkgs.lib.makeLibraryPath runtimeLibs;
            DOTNET_CLI_TELEMETRY_OPTOUT = "1";
          };
      });

      formatter = forAllSystems (pkgs: pkgs.nixfmt);
    };
}
