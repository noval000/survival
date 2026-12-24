using System;
using System.Collections.Generic;

namespace IslandSurvival.Player
{
    // Team size tiers for cooperative play (P2.21 / R37). A leader picks a tier
    // when forming a team; the roster never exceeds the tier's cap, and the cap
    // is the single source of truth shared by the runtime and the check. The
    // tiers mirror the roadmap names Solo/Duo/Trio/Squad/Group/Clan.
    public enum TeamMode { Solo = 1, Duo = 2, Trio = 3, Squad = 4, Group = 8, Clan = 16 }

    public enum TeamRole { None = 0, Member = 1, Leader = 2 }

    // A session-scoped, host-authoritative roster. Members are identified by
    // opaque string ids (client ids in LAN play), the leader is always the first
    // member, and no duplicate or empty id is allowed.
    public sealed class TeamRoster
    {
        private readonly List<string> members = new List<string>();

        public TeamMode Mode { get; private set; }
        public string Leader { get; private set; }
        public IReadOnlyList<string> Members => members;

        private TeamRoster() { }

        public static TeamRoster Create(string leader, TeamMode mode)
        {
            if (string.IsNullOrEmpty(leader) || !PlayerTeam.IsValidMode(mode)) return null;
            var roster = new TeamRoster { Mode = mode, Leader = leader };
            roster.members.Add(leader);
            return roster;
        }

        public int Count => members.Count;
        public bool IsFull => Count >= PlayerTeam.MaxMembers(Mode);
        public bool IsMember(string player) =>
            !string.IsNullOrEmpty(player) && members.Contains(player);
        public bool IsLeader(string player) =>
            !string.IsNullOrEmpty(player) && Leader == player;

        public bool AddMember(string player)
        {
            if (string.IsNullOrEmpty(player) || IsFull || members.Contains(player)) return false;
            members.Add(player);
            return true;
        }

        public bool RemoveMember(string player)
        {
            if (string.IsNullOrEmpty(player) || IsLeader(player)) return false;
            return members.Remove(player);
        }

        public void Disband()
        {
            members.Clear();
            Leader = null;
        }

        public bool IsValid()
        {
            if (!PlayerTeam.IsValidMode(Mode)) return false;
            if (string.IsNullOrEmpty(Leader)) return false;
            if (members.Count == 0 || members[0] != Leader) return false;
            if (members.Count > PlayerTeam.MaxMembers(Mode)) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var member in members)
                if (string.IsNullOrEmpty(member) || !seen.Add(member)) return false;
            return true;
        }

        public TeamRoster Clone()
        {
            var copy = new TeamRoster { Mode = Mode, Leader = Leader };
            copy.members.AddRange(members);
            return copy;
        }
    }

    // A pending invitation: the leader invites one specific player into the
    // leader's team mode. It expires after PlayerTeam.InviteLifetimeSeconds.
    public sealed class TeamInvite
    {
        public readonly string Leader;
        public readonly string Invitee;
        public readonly TeamMode Mode;
        public readonly double ExpiresAt;

        public TeamInvite(string leader, string invitee, TeamMode mode, double expiresAt)
        {
            Leader = leader;
            Invitee = invitee;
            Mode = mode;
            ExpiresAt = expiresAt;
        }

        public bool IsExpired(double now) => now >= ExpiresAt;
        public bool IsValid() =>
            !string.IsNullOrEmpty(Leader) && !string.IsNullOrEmpty(Invitee) &&
            Leader != Invitee && PlayerTeam.IsValidMode(Mode) &&
            !double.IsNaN(ExpiresAt) && !double.IsInfinity(ExpiresAt);
    }

    // Deterministic facade for team formation, invitations and membership. The
    // runtime and the Editor check share these helpers so the tiering, the
    // invitation lifecycle and the role model cannot drift apart.
    public static class PlayerTeam
    {
        public const double InviteLifetimeSeconds = 60d;

        public static bool IsValidMode(TeamMode mode) =>
            mode == TeamMode.Solo || mode == TeamMode.Duo || mode == TeamMode.Trio ||
            mode == TeamMode.Squad || mode == TeamMode.Group || mode == TeamMode.Clan;

        public static int MaxMembers(TeamMode mode)
        {
            switch (mode)
            {
                case TeamMode.Solo: return 1;
                case TeamMode.Duo: return 2;
                case TeamMode.Trio: return 3;
                case TeamMode.Squad: return 4;
                case TeamMode.Group: return 8;
                case TeamMode.Clan: return 16;
                default: return 0;
            }
        }

        public static string ModeLabel(TeamMode mode)
        {
            switch (mode)
            {
                case TeamMode.Solo: return "Соло";
                case TeamMode.Duo: return "Дуэт";
                case TeamMode.Trio: return "Трио";
                case TeamMode.Squad: return "Отряд";
                case TeamMode.Group: return "Группа";
                case TeamMode.Clan: return "Клан";
                default: return "";
            }
        }

        public static string RoleLabel(TeamRole role)
        {
            switch (role)
            {
                case TeamRole.Leader: return "Лидер";
                case TeamRole.Member: return "Участник";
                default: return "";
            }
        }

        public static TeamRole RoleOf(TeamRoster roster, string player)
        {
            if (roster == null || string.IsNullOrEmpty(player)) return TeamRole.None;
            if (roster.IsLeader(player)) return TeamRole.Leader;
            if (roster.IsMember(player)) return TeamRole.Member;
            return TeamRole.None;
        }

        public static bool CanInvite(TeamRoster roster, string actor, string invitee)
        {
            if (roster == null || !roster.IsValid() || !roster.IsLeader(actor)) return false;
            if (string.IsNullOrEmpty(invitee) || roster.IsMember(invitee)) return false;
            return !roster.IsFull;
        }

        public static TeamInvite CreateInvite(TeamRoster roster, string leader, string invitee, double now)
        {
            if (!CanInvite(roster, leader, invitee)) return null;
            return new TeamInvite(roster.Leader, invitee, roster.Mode, now + InviteLifetimeSeconds);
        }

        public static bool CanAccept(TeamRoster roster, TeamInvite invite, string invitee, double now)
        {
            if (roster == null || !roster.IsValid() || invite == null || !invite.IsValid()) return false;
            if (invite.Invitee != invitee) return false;
            if (invite.IsExpired(now)) return false;
            if (roster.IsMember(invitee)) return false;
            return invite.Leader == roster.Leader && invite.Mode == roster.Mode && !roster.IsFull;
        }

        public static bool Accept(TeamRoster roster, TeamInvite invite, string invitee, double now)
        {
            if (!CanAccept(roster, invite, invitee, now)) return false;
            return roster.AddMember(invitee);
        }

        public static bool CanLeave(TeamRoster roster, string player) =>
            roster != null && roster.IsValid() && roster.IsMember(player);

        // A leader leaving disbands the team; a member leaving just drops out.
        public static void Leave(TeamRoster roster, string player)
        {
            if (roster == null) return;
            if (roster.IsLeader(player)) roster.Disband();
            else roster.RemoveMember(player);
        }

        public static bool CanKick(TeamRoster roster, string actor, string target) =>
            roster != null && roster.IsValid() && roster.IsLeader(actor) &&
            !string.IsNullOrEmpty(target) && roster.IsMember(target) && !roster.IsLeader(target);

        public static bool Kick(TeamRoster roster, string actor, string target)
        {
            if (!CanKick(roster, actor, target)) return false;
            return roster.RemoveMember(target);
        }

#if UNITY_EDITOR
        // Deterministic contract of team formation, invitations and membership,
        // runnable without a scene, transport or saves.
        internal static void CheckTeamContract()
        {
            if (MaxMembers(TeamMode.Solo) != 1 || MaxMembers(TeamMode.Duo) != 2 ||
                MaxMembers(TeamMode.Trio) != 3 || MaxMembers(TeamMode.Squad) != 4 ||
                MaxMembers(TeamMode.Group) != 8 || MaxMembers(TeamMode.Clan) != 16 ||
                MaxMembers((TeamMode)999) != 0 || IsValidMode((TeamMode)999))
                throw new InvalidOperationException("Неверные пределы состава команд");
            if (ModeLabel(TeamMode.Solo) != "Соло" || ModeLabel(TeamMode.Duo) != "Дуэт" ||
                ModeLabel(TeamMode.Trio) != "Трио" || ModeLabel(TeamMode.Squad) != "Отряд" ||
                ModeLabel(TeamMode.Group) != "Группа" || ModeLabel(TeamMode.Clan) != "Клан" ||
                ModeLabel((TeamMode)999) != "")
                throw new InvalidOperationException("Неверные русские подписи режимов команд");
            if (RoleLabel(TeamRole.Leader) != "Лидер" || RoleLabel(TeamRole.Member) != "Участник" ||
                RoleLabel(TeamRole.None) != "")
                throw new InvalidOperationException("Неверные русские подписи ролей команд");

            var squad = TeamRoster.Create("leader", TeamMode.Squad);
            if (squad == null || !squad.IsValid() || squad.Count != 1 || !squad.IsLeader("leader") ||
                !squad.IsMember("leader") || squad.IsFull)
                throw new InvalidOperationException("Команда создаётся с одним лидером");
            if (TeamRoster.Create(null, TeamMode.Duo) != null ||
                TeamRoster.Create("", TeamMode.Duo) != null ||
                TeamRoster.Create("leader", (TeamMode)999) != null)
                throw new InvalidOperationException("Команда отклоняет пустого лидера и неверный режим");

            if (!CanInvite(squad, "leader", "a") || CanInvite(squad, "a", "b") ||
                CanInvite(squad, "leader", "leader") || CanInvite(squad, "leader", ""))
                throw new InvalidOperationException("Приглашать может только лидер и только нового участника");

            var invite = CreateInvite(squad, "leader", "a", 100d);
            if (invite == null || !invite.IsValid() || invite.Leader != "leader" ||
                invite.Invitee != "a" || invite.Mode != TeamMode.Squad ||
                Math.Abs(invite.ExpiresAt - (100d + InviteLifetimeSeconds)) > 1e-9)
                throw new InvalidOperationException("Приглашение несёт лидера, цель, режим и срок");

            if (!CanAccept(squad, invite, "a", 100d) || CanAccept(squad, invite, "b", 100d) ||
                CanAccept(squad, invite, "a", 100d + InviteLifetimeSeconds) ||
                CanAccept(squad, invite, "a", double.NaN))
                throw new InvalidOperationException("Принять может только цель в срок действия");

            if (!Accept(squad, invite, "a", 100d) || !squad.IsMember("a") || squad.Count != 2 ||
                Accept(squad, invite, "a", 100d))
                throw new InvalidOperationException("Принятие добавляет участника ровно один раз");

            squad.AddMember("b");
            squad.AddMember("c");
            if (!squad.IsFull || squad.Count != 4 || CanInvite(squad, "leader", "d"))
                throw new InvalidOperationException("Полный состав больше не принимает участников");
            if (!squad.IsValid())
                throw new InvalidOperationException("Полный состав нарушает инварианты");

            if (RoleOf(squad, "leader") != TeamRole.Leader || RoleOf(squad, "a") != TeamRole.Member ||
                RoleOf(squad, "stranger") != TeamRole.None)
                throw new InvalidOperationException("Неверное определение роли в команде");

            if (!CanKick(squad, "leader", "a") || CanKick(squad, "a", "b") ||
                CanKick(squad, "leader", "leader") || CanKick(squad, "leader", "stranger"))
                throw new InvalidOperationException("Исключать может только лидер и только участника");
            if (!Kick(squad, "leader", "a") || squad.IsMember("a") || squad.Count != 3 ||
                Kick(squad, "leader", "a"))
                throw new InvalidOperationException("Исключение удаляет участника ровно один раз");

            var duo = TeamRoster.Create("leader", TeamMode.Duo);
            duo.AddMember("a");
            PlayerTeam.Leave(duo, "a");
            if (duo.IsMember("a") || duo.Count != 1 || !duo.IsValid())
                throw new InvalidOperationException("Участник выходит из команды без урона составу");
            PlayerTeam.Leave(duo, "leader");
            if (duo.Count != 0 || duo.Leader != null)
                throw new InvalidOperationException("Выход лидера распускает команду");
        }
#endif
    }
}
