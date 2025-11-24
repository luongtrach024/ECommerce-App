
class Role {
  final int roleID;
  final String roleName;
  final String description;

  Role({
    required this.roleID,
    required this.roleName,
    required this.description,
  });

  factory Role.fromJson(Map<String, dynamic> json) {
    return Role(
      roleID: json['roleID'],
      roleName: json['roleName'],
      description: json['description'],
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'roleID': roleID,
      'roleName': roleName,
      'description': description,
    };
  }
}