{
  description = "devShell for XExtractor";

  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";
  };

  outputs = { self, nixpkgs, ... }: let
    # system should match the system you are running on
    system = "x86_64-linux";
  in {
    devShells."${system}".default = let
      pkgs = import nixpkgs { inherit system; };
    in
      pkgs.mkShellNoCC {
        packages = with pkgs; [
          dotnet-sdk_10
        ];
      };
  };
}
