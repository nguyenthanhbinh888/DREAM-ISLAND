using System;
using System.Collections.Generic;
using DreamIsland.Inventory;

namespace DreamIsland.Social
{
    public sealed class IslandMailEntry
    {
        public string MailId { get; }
        public string Sender { get; }
        public string Subject { get; }
        public string Body { get; }
        public string GiftItemId { get; }
        public int GiftAmount { get; }

        public IslandMailEntry(
            string mailId,
            string sender,
            string subject,
            string body,
            string giftItemId = "",
            int giftAmount = 0)
        {
            MailId = mailId ?? string.Empty;
            Sender = sender ?? string.Empty;
            Subject = subject ?? string.Empty;
            Body = body ?? string.Empty;
            GiftItemId = giftItemId ?? string.Empty;
            GiftAmount = giftAmount > 0 ? giftAmount : 0;
        }
    }

    /// <summary>
    /// Manages cozy island letters delivered to the cottage mailbox with single-claim attachment protection.
    /// </summary>
    public sealed class MailboxService
    {
        private readonly List<IslandMailEntry> _inbox = new List<IslandMailEntry>();
        private readonly HashSet<string> _claimedMailIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _readMailIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly InventoryService _inventory;

        public event Action MailboxChanged;

        public int UnreadCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _inbox.Count; i++)
                {
                    if (!_readMailIds.Contains(_inbox[i].MailId)) count++;
                }
                return count;
            }
        }

        public MailboxService(InventoryService inventory)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            DeliverDefaultWelcomeLetters();
        }

        public void DeliverDefaultWelcomeLetters()
        {
            Deliver(new IslandMailEntry(
                "mail_welcome_day1",
                "Thị trưởng Đảo Mơ",
                "Chào mừng đến với Dream Island!",
                "Chúc bạn có những ngày bình yên tại Home Cove.\nHãy ghé Quầy hàng nói chuyện với Bác Ba, dạo chơi cùng Bé Mây ở cầu tàu và trang trí căn nhà theo ý thích nhé!",
                "seed_sunflower",
                1));
        }

        public void Deliver(IslandMailEntry mail)
        {
            if (mail == null || string.IsNullOrWhiteSpace(mail.MailId)) return;
            for (int i = 0; i < _inbox.Count; i++)
            {
                if (string.Equals(_inbox[i].MailId, mail.MailId, StringComparison.Ordinal)) return;
            }

            _inbox.Add(mail);
            MailboxChanged?.Invoke();
        }

        public IReadOnlyList<IslandMailEntry> GetInbox() => _inbox;
        public bool IsRead(string mailId) => _readMailIds.Contains(mailId);
        public bool IsGiftClaimed(string mailId) => _claimedMailIds.Contains(mailId);

        public void MarkRead(string mailId)
        {
            if (!string.IsNullOrWhiteSpace(mailId) && _readMailIds.Add(mailId))
            {
                MailboxChanged?.Invoke();
            }
        }

        public bool TryClaimAttachment(string mailId, out string message)
        {
            IslandMailEntry entry = null;
            for (int i = 0; i < _inbox.Count; i++)
            {
                if (string.Equals(_inbox[i].MailId, mailId, StringComparison.Ordinal))
                {
                    entry = _inbox[i];
                    break;
                }
            }

            if (entry == null)
            {
                message = "Không tìm thấy lá thư.";
                return false;
            }

            MarkRead(mailId);
            if (string.IsNullOrWhiteSpace(entry.GiftItemId) || entry.GiftAmount <= 0)
            {
                message = "Thư này không có quà đính kèm.";
                return false;
            }

            if (_claimedMailIds.Contains(mailId))
            {
                message = "Bạn đã nhận quà từ lá thư này rồi.";
                return false;
            }

            if (!_inventory.CanAddExact(entry.GiftItemId, entry.GiftAmount))
            {
                message = "Túi đồ đầy! Hãy dọn bớt chỗ rồi mở lại hòm thư.";
                return false;
            }

            if (!_inventory.TryAddExact(entry.GiftItemId, entry.GiftAmount).Succeeded)
            {
                message = "Không thể nhận quà lúc này.";
                return false;
            }

            _claimedMailIds.Add(mailId);
            MailboxChanged?.Invoke();
            message = $"Đã nhận quà từ {entry.Sender}!";
            return true;
        }

        public List<string> GetReadIdsSnapshot() => new List<string>(_readMailIds);
        public List<string> GetClaimedIdsSnapshot() => new List<string>(_claimedMailIds);

        public void LoadState(IEnumerable<string> readIds, IEnumerable<string> claimedIds)
        {
            _readMailIds.Clear();
            _claimedMailIds.Clear();

            if (readIds != null)
            {
                foreach (string id in readIds)
                {
                    if (!string.IsNullOrWhiteSpace(id)) _readMailIds.Add(id);
                }
            }

            if (claimedIds != null)
            {
                foreach (string id in claimedIds)
                {
                    if (!string.IsNullOrWhiteSpace(id)) _claimedMailIds.Add(id);
                }
            }

            MailboxChanged?.Invoke();
        }
    }
}
