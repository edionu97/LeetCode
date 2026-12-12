public class Solution 
{
    public int Search(int[] nums, int target)
    {
        int lowestItemIndex = GetIndexOfLowestElement(nums);

        if (target < nums[lowestItemIndex])
        {
            return -1;
        }

        if (target == nums[lowestItemIndex])
        {
            return lowestItemIndex;
        }

        // The pivot splits the rotated array into two sorted ranges.
        if (target > nums[^1])
        {
            return BinarySearch(0, lowestItemIndex - 1, nums, target);
        }

        if (target < nums[^1])
        {
            return BinarySearch(lowestItemIndex, nums.Length - 2, nums, target);
        }

        return nums.Length - 1;

        static int BinarySearch(int left, int right, int[] nums, int target)
        {
            if (left < 0 || right >= nums.Length || left > right)
            {
                return -1;
            }

            while (left <= right)
            {
                int mid = left + ((right - left) >> 1);

                if (nums[mid] == target)
                {
                    return mid;
                }

                if (nums[mid] < target)
                {
                    left = mid + 1;
                    continue;
                }

                right = mid - 1;
            }

            return -1;
        }

        // Finds the rotation pivot, which is the index of the minimum element.
        static int GetIndexOfLowestElement(int[] nums)
        {
            if (nums.Length <= 1 || nums[0] < nums[^1])
            {
                return 0;
            }

            int left = 0, right = nums.Length - 2;

            while (left <= right)
            {
                int mid = left + ((right - left) >> 1);

                if (nums[mid] > nums[^1])
                {
                    left = mid + 1;
                    continue;
                }

                right = mid - 1;
            }

            return left;
        }
    }
}